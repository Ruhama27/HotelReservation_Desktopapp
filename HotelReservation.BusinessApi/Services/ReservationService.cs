using System.Data;
using System.Text.RegularExpressions;
using HotelReservation.BusinessApi.DTOs;
using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using ReservationServiceEntity = HotelReservation.Data.Entities.ReservationService;

namespace HotelReservation.BusinessApi.Services
{
    public class ReservationService : IReservationService
    {
        private static readonly SemaphoreSlim _allocationLock = new(1, 1);

        private readonly AppDbContext _context;
        private readonly ILogger<ReservationService> _logger;
        private readonly int _maxAdvanceBookingDays;
        private readonly int _noShowGraceDays;

        public ReservationService(
            AppDbContext context,
            ILogger<ReservationService> logger,
            IConfiguration? configuration = null)
        {
            _context = context;
            _logger = logger;
            _maxAdvanceBookingDays = Math.Max(1, configuration?.GetValue<int?>("ReservationPolicy:MaxAdvanceBookingDays") ?? 7);
            _noShowGraceDays = Math.Max(0, configuration?.GetValue<int?>("ReservationPolicy:NoShowGraceDays") ?? 7);
        }

        public async Task<List<ReservationDto>> GetAllAsync(string? search = null)
        {
            await CancelExpiredNoShowsAsync();

            IQueryable<Reservation> query = _context.Reservations
                .AsNoTracking()
                .Include(r => r.Room)
                .Include(r => r.ReservationServices)
                    .ThenInclude(rs => rs.HotelService);

            if (!string.IsNullOrWhiteSpace(search))
            {
                string term = search.Trim().ToLower();
                query = query.Where(r =>
                    r.GuestName.ToLower().Contains(term) ||
                    r.TransactionRef.ToLower().Contains(term) ||
                    r.ReservationCode.ToLower().Contains(term) ||
                    (r.Room != null && r.Room.RoomNumber.ToLower().Contains(term)));
            }

            var items = await query
                .OrderByDescending(r => r.Id)
                .ToListAsync();

            return items.Select(MapToDto).ToList();
        }

        public async Task<ReservationDto?> GetByIdAsync(int id)
        {
            var item = await _context.Reservations
                .AsNoTracking()
                .Include(r => r.Room)
                .Include(r => r.ReservationServices)
                    .ThenInclude(rs => rs.HotelService)
                .FirstOrDefaultAsync(r => r.Id == id);

            return item == null ? null : MapToDto(item);
        }

        public async Task<(bool Success, string Message, ReservationDto? Data)> CreateAsync(CreateReservationDto dto)
        {
            DateTime checkIn = dto.CheckIn.Date;
            DateTime checkOut = dto.CheckOut.Date;

            if (checkIn < DateTime.Today)
            {
                return (false, "Check-in date cannot be in the past.", null);
            }

            if (checkIn > DateTime.Today.AddDays(_maxAdvanceBookingDays))
            {
                return (false, $"Reservations can only be made up to {_maxAdvanceBookingDays} days before arrival.", null);
            }

            if (checkOut <= checkIn)
            {
                return (false, "Check-out date must be after check-in date.", null);
            }

            string normalizedRequested = NormalizeRoomType(dto.RoomType);
            if (string.IsNullOrWhiteSpace(normalizedRequested))
            {
                return (false, "Room type is required.", null);
            }

            await _allocationLock.WaitAsync();
            IDbContextTransaction? transaction = null;
            try
            {
                if (_context.Database.IsRelational())
                {
                    transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                }

                var candidateRooms = await _context.Rooms
                    .OrderBy(r => r.RoomNumber)
                    .ToListAsync();

                var matchingRooms = candidateRooms
                    .Where(r => MatchesRequestedRoomType(r.RoomType, normalizedRequested))
                    .ToList();

                if (matchingRooms.Count == 0)
                {
                    return (false, $"No rooms of type '{normalizedRequested}' exist.", null);
                }

                var matchingRoomIds = matchingRooms.Select(r => r.Id).ToList();

                var conflictingRoomIds = await _context.Reservations
                    .Where(r => matchingRoomIds.Contains(r.RoomId)
                             && (r.StayStatus == StayStatus.Booked || r.StayStatus == StayStatus.CheckedIn)
                             && r.CheckIn < checkOut
                             && r.CheckOut > checkIn)
                    .Select(r => r.RoomId)
                    .Distinct()
                    .ToListAsync();

                bool isTodayArrival = checkIn == DateTime.Today;

                Room? assignedRoom = matchingRooms.FirstOrDefault(r =>
                    !conflictingRoomIds.Contains(r.Id) &&
                    (!isTodayArrival || r.Status == RoomStatus.Available));

                if (assignedRoom == null)
                {
                    _logger.LogWarning("Reservation rejected for {Guest}: no {RoomType} available for {CheckIn:yyyy-MM-dd} to {CheckOut:yyyy-MM-dd}.",
                        dto.GuestName, normalizedRequested, checkIn, checkOut);
                    return (false, $"No {normalizedRequested} rooms are available for the selected dates ({checkIn:MMM dd} - {checkOut:MMM dd}).", null);
                }

                var selectedServices = dto.ServiceIds != null && dto.ServiceIds.Count > 0
                    ? await _context.Services.Where(s => dto.ServiceIds.Contains(s.Id) && s.IsAvailable).ToListAsync()
                    : new List<HotelService>();

                int nights = Math.Max(1, (checkOut - checkIn).Days);
                decimal total = (nights * assignedRoom.NightlyRate) + selectedServices.Sum(s => s.Price);

                var reservation = new Reservation
                {
                    ReservationCode = await GenerateUniqueReservationCodeAsync(),
                    GuestName = dto.GuestName.Trim(),
                    PhoneNumber = dto.PhoneNumber.Trim(),
                    RoomId = assignedRoom.Id,
                    Room = assignedRoom,
                    CheckIn = checkIn,
                    CheckOut = checkOut,
                    TotalPrice = total,
                    PaymentMethod = dto.PaymentMethod.Trim(),
                    TransactionRef = dto.TransactionRef.Trim(),
                    PaymentStatus = PaymentStatus.PendingVerification,
                    StayStatus = StayStatus.Booked,
                    CreatedAt = DateTime.UtcNow,
                    ReservationServices = selectedServices.Select(s => new ReservationServiceEntity
                    {
                        HotelServiceId = s.Id,
                        HotelService = s,
                        PriceAtBooking = s.Price
                    }).ToList()
                };

                _context.Reservations.Add(reservation);
                await _context.SaveChangesAsync();

                if (transaction != null)
                {
                    await transaction.CommitAsync();
                }

                _logger.LogInformation("Created reservation {Code} for {Guest} in Room #{RoomNumber} ({RoomType}, {Total} ETB).",
                    reservation.ReservationCode, reservation.GuestName, assignedRoom.RoomNumber, assignedRoom.RoomType, reservation.TotalPrice);

                return (true, "Reservation created.", MapToDto(reservation));
            }
            catch (DbUpdateConcurrencyException ex)
            {
                if (transaction != null) await transaction.RollbackAsync();
                _logger.LogWarning(ex, "Concurrency conflict creating reservation for {Guest}.", dto.GuestName);
                return (false, "Room availability changed due to a simultaneous booking. Please try again.", null);
            }
            catch (DbUpdateException ex)
            {
                if (transaction != null) await transaction.RollbackAsync();
                _logger.LogWarning(ex, "Database conflict creating reservation for {Guest}.", dto.GuestName);
                return (false, "Could not complete reservation due to a booking conflict. Please try again.", null);
            }
            finally
            {
                if (transaction != null) await transaction.DisposeAsync();
                _allocationLock.Release();
            }
        }

        public async Task<(bool Success, string Message, ReservationDto? Data)> UpdateAsync(int id, UpdateReservationDto dto)
        {
            var reservation = await LoadReservationWithDetailsAsync(id);
            if (reservation == null)
            {
                return (false, "Reservation not found.", null);
            }

            if (!TryParsePaymentStatus(dto.PaymentStatus, out var parsedPayment))
            {
                return (false, $"Invalid payment status '{dto.PaymentStatus}'.", null);
            }

            if (!TryParseStayStatus(dto.StayStatus, out var parsedStay))
            {
                return (false, $"Invalid stay status '{dto.StayStatus}'.", null);
            }

            reservation.GuestName = dto.GuestName.Trim();
            reservation.PhoneNumber = dto.PhoneNumber.Trim();
            reservation.PaymentStatus = parsedPayment;
            reservation.StayStatus = parsedStay;

            await _context.SaveChangesAsync();
            _logger.LogInformation("Updated reservation #{Id} ({Guest}).", reservation.Id, reservation.GuestName);

            return (true, "Reservation updated.", MapToDto(reservation));
        }

        public async Task<(bool Success, string Message, ReservationDto? Data)> VerifyPaymentAsync(int id)
        {
            var reservation = await LoadReservationWithDetailsAsync(id);
            if (reservation == null)
            {
                return (false, "Reservation not found.", null);
            }

            if (reservation.StayStatus == StayStatus.Cancelled || reservation.StayStatus == StayStatus.NoShow)
            {
                return (false, $"Cannot verify payment for a {reservation.StayStatus} reservation.", null);
            }

            if (reservation.StayStatus == StayStatus.CheckedOut)
            {
                return (false, "Cannot verify payment for a checked-out reservation.", null);
            }

            if (reservation.PaymentStatus == PaymentStatus.Paid)
            {
                return (false, "Payment has already been verified.", null);
            }

            if (reservation.PaymentStatus != PaymentStatus.PendingVerification)
            {
                return (false, $"Only pending payments can be verified (current status: {reservation.PaymentStatus}).", null);
            }

            reservation.PaymentStatus = PaymentStatus.Paid;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Payment verified for reservation #{Id} ({Guest}).", reservation.Id, reservation.GuestName);
            return (true, "Payment verified.", MapToDto(reservation));
        }

        public async Task<(bool Success, string Message, ReservationDto? Data)> RejectPaymentAsync(int id)
        {
            var reservation = await LoadReservationWithDetailsAsync(id);
            if (reservation == null)
            {
                return (false, "Reservation not found.", null);
            }

            if (reservation.StayStatus == StayStatus.CheckedIn || reservation.StayStatus == StayStatus.CheckedOut)
            {
                return (false, $"Cannot reject payment for a guest who is already {reservation.StayStatus}.", null);
            }

            if (reservation.StayStatus == StayStatus.Cancelled || reservation.StayStatus == StayStatus.NoShow)
            {
                return (false, $"Reservation is already {reservation.StayStatus}.", null);
            }

            if (reservation.PaymentStatus != PaymentStatus.PendingVerification)
            {
                return (false, $"Only pending payments can be rejected (current status: {reservation.PaymentStatus}).", null);
            }

            reservation.PaymentStatus = PaymentStatus.Rejected;
            reservation.StayStatus = StayStatus.Cancelled;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Payment rejected and reservation #{Id} ({Guest}) cancelled.", reservation.Id, reservation.GuestName);
            return (true, "Payment rejected and reservation cancelled.", MapToDto(reservation));
        }

        public async Task<(bool Success, string Message, ReservationDto? Data)> CheckInAsync(int id)
        {
            var reservation = await LoadReservationWithDetailsAsync(id);
            if (reservation == null)
            {
                return (false, "Reservation not found.", null);
            }

            if (reservation.StayStatus != StayStatus.Booked)
            {
                return (false, $"Only booked reservations can check in (current status: {reservation.StayStatus}).", null);
            }

            if (reservation.PaymentStatus != PaymentStatus.Paid)
            {
                return (false, "Payment must be verified (Paid) before check-in.", null);
            }

            DateTime today = DateTime.Today;
            if (today < reservation.CheckIn.Date || today >= reservation.CheckOut.Date)
            {
                return (false, $"Check-in is only permitted between {reservation.CheckIn:yyyy-MM-dd} and {reservation.CheckOut.AddDays(-1):yyyy-MM-dd}.", null);
            }

            if (reservation.Room == null)
            {
                return (false, "Assigned room was not found.", null);
            }

            if (reservation.Room.Status != RoomStatus.Available)
            {
                return (false, $"Room #{reservation.Room.RoomNumber} is currently {reservation.Room.Status} and cannot be checked into.", null);
            }

            reservation.StayStatus = StayStatus.CheckedIn;
            reservation.Room.Status = RoomStatus.Occupied;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Checked in guest {Guest} to Room #{RoomNumber}.",
                reservation.GuestName, reservation.Room.RoomNumber);

            return (true, $"Guest checked into Room #{reservation.Room.RoomNumber}.", MapToDto(reservation));
        }

        public async Task<(bool Success, string Message, ReservationDto? Data)> CheckOutAsync(int id)
        {
            var reservation = await LoadReservationWithDetailsAsync(id);
            if (reservation == null)
            {
                return (false, "Reservation not found.", null);
            }

            if (reservation.StayStatus == StayStatus.CheckedOut)
            {
                return (false, "Guest has already checked out.", null);
            }

            if (reservation.StayStatus != StayStatus.CheckedIn)
            {
                return (false, $"Only checked-in guests can check out (current status: {reservation.StayStatus}).", null);
            }

            reservation.StayStatus = StayStatus.CheckedOut;
            if (reservation.Room != null)
            {
                reservation.Room.Status = RoomStatus.Cleaning;
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Checked out guest {Guest} from Room #{RoomNumber}.",
                reservation.GuestName, reservation.Room?.RoomNumber);

            return (true, "Guest checked out. Room set to Cleaning.", MapToDto(reservation));
        }

        public async Task<(bool Success, string Message, ReservationDto? Data)> CancelAsync(int id)
        {
            var reservation = await LoadReservationWithDetailsAsync(id);
            if (reservation == null)
            {
                return (false, "Reservation not found.", null);
            }

            if (reservation.StayStatus == StayStatus.CheckedOut)
            {
                return (false, "Cannot cancel a reservation that has already checked out.", null);
            }

            if (reservation.StayStatus == StayStatus.CheckedIn)
            {
                return (false, "Cannot cancel a checked-in reservation. Please check out the guest instead.", null);
            }

            if (reservation.StayStatus == StayStatus.Cancelled || reservation.StayStatus == StayStatus.NoShow)
            {
                return (false, $"Reservation is already {reservation.StayStatus}.", null);
            }

            reservation.StayStatus = StayStatus.Cancelled;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Cancelled reservation #{Id} ({Guest}).", reservation.Id, reservation.GuestName);
            return (true, "Reservation cancelled.", MapToDto(reservation));
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            var reservation = await _context.Reservations
                .Include(r => r.Room)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (reservation == null)
            {
                return (false, "Reservation not found.");
            }

            if (reservation.StayStatus == StayStatus.CheckedIn)
            {
                return (false, "Cannot cancel or delete a checked-in reservation. Please check out the guest first.");
            }

            if (reservation.StayStatus == StayStatus.CheckedOut)
            {
                return (false, "Cannot delete historical checked-out reservation records.");
            }

            if (reservation.StayStatus == StayStatus.Booked)
            {
                // Preserve reservation history by cancelling instead of deleting.
                reservation.StayStatus = StayStatus.Cancelled;
                await _context.SaveChangesAsync();

                _logger.LogInformation("Cancelled booked reservation #{Id} ({Guest}) via delete request.", id, reservation.GuestName);
                return (true, "Reservation cancelled and history preserved.");
            }

            return (false, $"Reservation is already {reservation.StayStatus}; historical record preserved.");
        }

        public async Task<DashboardSummaryDto> GetSummaryAsync()
        {
            await CancelExpiredNoShowsAsync();

            var rooms = await _context.Rooms.AsNoTracking().ToListAsync();
            var reservations = await _context.Reservations.AsNoTracking().ToListAsync();
            var today = DateTime.Today;

            var breakdown = rooms
                .GroupBy(r => r.RoomType)
                .Select(g => new RoomTypeSummaryDto
                {
                    RoomType = g.Key,
                    Total = g.Count(),
                    Available = g.Count(r => r.Status == RoomStatus.Available),
                    Occupied = g.Count(r => r.Status == RoomStatus.Occupied),
                    Cleaning = g.Count(r => r.Status == RoomStatus.Cleaning)
                })
                .OrderBy(b => b.RoomType)
                .ToList();

            return new DashboardSummaryDto
            {
                TotalRooms = rooms.Count,
                OccupiedRooms = rooms.Count(r => r.Status == RoomStatus.Occupied),
                ArrivesToday = reservations.Count(r => r.CheckIn.Date == today && r.StayStatus == StayStatus.Booked),
                DeparturesToday = reservations.Count(r => r.CheckOut.Date == today && (r.StayStatus == StayStatus.CheckedIn || r.StayStatus == StayStatus.Booked)),
                PendingPayments = reservations.Count(r =>
                    r.PaymentStatus == PaymentStatus.PendingVerification &&
                    r.StayStatus != StayStatus.Cancelled &&
                    r.StayStatus != StayStatus.NoShow),
                TotalRevenue = reservations
                    .Where(r => r.PaymentStatus == PaymentStatus.Paid && r.StayStatus != StayStatus.Cancelled)
                    .Sum(r => r.TotalPrice),
                RoomBreakdown = breakdown
            };
        }

        public async Task<int> CancelExpiredNoShowsAsync()
        {
            DateTime cutoffDate = DateTime.Today.AddDays(-_noShowGraceDays);

            var expired = await _context.Reservations
                .Where(r => r.StayStatus == StayStatus.Booked && r.CheckIn.Date < cutoffDate)
                .ToListAsync();

            if (expired.Count == 0) return 0;

            foreach (var reservation in expired)
            {
                reservation.StayStatus = reservation.PaymentStatus == PaymentStatus.Paid
                    ? StayStatus.NoShow
                    : StayStatus.Cancelled;
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Processed {Count} expired no-show/unpaid reservation(s).", expired.Count);
            return expired.Count;
        }

        private async Task<Reservation?> LoadReservationWithDetailsAsync(int id)
        {
            return await _context.Reservations
                .Include(r => r.Room)
                .Include(r => r.ReservationServices)
                    .ThenInclude(rs => rs.HotelService)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        private async Task<string> GenerateUniqueReservationCodeAsync()
        {
            for (int i = 0; i < 10; i++)
            {
                string code = $"RES{Random.Shared.Next(1000, 9999)}";
                if (!await _context.Reservations.AnyAsync(r => r.ReservationCode == code))
                {
                    return code;
                }
            }
            return $"RES{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        }

        private static string NormalizeRoomType(string? roomType)
        {
            if (string.IsNullOrWhiteSpace(roomType)) return string.Empty;
            string cleaned = Regex.Replace(roomType.Trim(), @"\s*\([^)]*\)\s*$", string.Empty).Trim();
            return cleaned;
        }

        private static bool MatchesRequestedRoomType(string roomType, string requested)
        {
            string normRoom = NormalizeRoomType(roomType);
            if (string.Equals(normRoom, requested, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // Allow broad category requests ("Standard", "Deluxe", "Suite") without matching unrelated types.
            if (string.Equals(requested, "Standard", StringComparison.OrdinalIgnoreCase))
                return normRoom.StartsWith("Standard", StringComparison.OrdinalIgnoreCase);

            if (string.Equals(requested, "Deluxe", StringComparison.OrdinalIgnoreCase))
                return normRoom.StartsWith("Deluxe", StringComparison.OrdinalIgnoreCase);

            if (string.Equals(requested, "Suite", StringComparison.OrdinalIgnoreCase))
                return normRoom.EndsWith("Suite", StringComparison.OrdinalIgnoreCase);

            return false;
        }

        private static bool TryParsePaymentStatus(string? value, out PaymentStatus status)
        {
            if (Enum.TryParse(value?.Trim(), true, out status)) return true;
            string v = (value ?? string.Empty).Trim();
            if (v.Equals("Pending Verification", StringComparison.OrdinalIgnoreCase)) { status = PaymentStatus.PendingVerification; return true; }
            if (v.Equals("Paid (Verified)", StringComparison.OrdinalIgnoreCase)) { status = PaymentStatus.Paid; return true; }
            if (v.Equals("Rejected (Unpaid)", StringComparison.OrdinalIgnoreCase)) { status = PaymentStatus.Rejected; return true; }
            return false;
        }

        private static bool TryParseStayStatus(string? value, out StayStatus status)
        {
            if (Enum.TryParse(value?.Trim(), true, out status)) return true;
            string v = (value ?? string.Empty).Trim();
            if (v.Equals("Active", StringComparison.OrdinalIgnoreCase)) { status = StayStatus.Booked; return true; }
            if (v.Equals("Departed", StringComparison.OrdinalIgnoreCase)) { status = StayStatus.CheckedOut; return true; }
            return false;
        }

        private static ReservationDto MapToDto(Reservation r) => new()
        {
            Id = r.Id,
            ReservationCode = r.ReservationCode,
            GuestName = r.GuestName,
            PhoneNumber = r.PhoneNumber,
            RoomNumber = r.Room?.RoomNumber ?? string.Empty,
            RoomType = r.Room?.RoomType ?? string.Empty,
            CheckIn = r.CheckIn,
            CheckOut = r.CheckOut,
            TotalPrice = r.TotalPrice,
            PaymentMethod = r.PaymentMethod,
            TransactionRef = r.TransactionRef,
            PaymentStatus = r.PaymentStatus.ToString(),
            StayStatus = r.StayStatus.ToString(),
            SelectedServices = r.ReservationServices
                .Where(rs => rs.HotelService != null)
                .Select(rs => rs.HotelService!.Name)
                .ToList()
        };
    }
}
