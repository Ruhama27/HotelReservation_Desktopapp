using HotelReservation.BusinessApi.DTOs;
using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using Microsoft.EntityFrameworkCore;
using ReservationServiceEntity = HotelReservation.Data.Entities.ReservationService;

namespace HotelReservation.BusinessApi.Services
{
    public class ReservationService : IReservationService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<ReservationService> _logger;

        public ReservationService(AppDbContext context, ILogger<ReservationService> logger)
        {
            _context = context;
            _logger = logger;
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
            if (dto.CheckIn.Date < DateTime.Today)
            {
                return (false, "Check-in date cannot be in the past.", null);
            }

            if (dto.CheckIn.Date > DateTime.Today.AddDays(7))
            {
                return (false, "Reservations can only be made up to 7 days (1 week) before arrival.", null);
            }

            if (dto.CheckOut.Date <= dto.CheckIn.Date)
            {
                return (false, "Check-out date must be after check-in date.", null);
            }

            // Allocate an available room matching requested type, or any available room
            string requested = dto.RoomType.Trim();
            var availableRooms = await _context.Rooms
                .Where(r => r.Status == RoomStatus.Available)
                .OrderBy(r => r.RoomNumber)
                .ToListAsync();

            Room? assignedRoom = availableRooms.FirstOrDefault(r =>
                r.RoomType.Contains(requested, StringComparison.OrdinalIgnoreCase) ||
                requested.Contains(r.RoomType, StringComparison.OrdinalIgnoreCase))
                ?? availableRooms.FirstOrDefault();

            if (assignedRoom == null)
            {
                _logger.LogWarning("Reservation rejected for {Guest}: no available rooms.", dto.GuestName);
                return (false, "No rooms are currently available.", null);
            }

            var selectedServices = dto.ServiceIds != null && dto.ServiceIds.Count > 0
                ? await _context.Services.Where(s => dto.ServiceIds.Contains(s.Id) && s.IsAvailable).ToListAsync()
                : new List<HotelService>();

            int nights = Math.Max(1, (dto.CheckOut.Date - dto.CheckIn.Date).Days);
            decimal total = (nights * assignedRoom.NightlyRate) + selectedServices.Sum(s => s.Price);

            assignedRoom.Status = RoomStatus.Occupied;

            var reservation = new Reservation
            {
                ReservationCode = $"RES{Random.Shared.Next(1000, 9999)}",
                GuestName = dto.GuestName.Trim(),
                PhoneNumber = dto.PhoneNumber.Trim(),
                RoomId = assignedRoom.Id,
                Room = assignedRoom,
                CheckIn = dto.CheckIn.Date,
                CheckOut = dto.CheckOut.Date,
                TotalPrice = total,
                PaymentMethod = dto.PaymentMethod.Trim(),
                TransactionRef = dto.TransactionRef.Trim(),
                PaymentStatus = "Pending Verification",
                StayStatus = "Active",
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

            _logger.LogInformation("Created reservation {Code} for {Guest} in Room #{RoomNumber} ({Total} ETB).",
                reservation.ReservationCode, reservation.GuestName, assignedRoom.RoomNumber, reservation.TotalPrice);

            return (true, "Reservation created.", MapToDto(reservation));
        }

        public async Task<(bool Success, string Message, ReservationDto? Data)> UpdateAsync(int id, UpdateReservationDto dto)
        {
            var reservation = await _context.Reservations
                .Include(r => r.Room)
                .Include(r => r.ReservationServices)
                    .ThenInclude(rs => rs.HotelService)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (reservation == null)
            {
                return (false, "Reservation not found.", null);
            }

            reservation.GuestName = dto.GuestName.Trim();
            reservation.PhoneNumber = dto.PhoneNumber.Trim();
            reservation.PaymentStatus = dto.PaymentStatus.Trim();
            reservation.StayStatus = dto.StayStatus.Trim();

            await _context.SaveChangesAsync();
            _logger.LogInformation("Updated reservation #{Id} ({Guest}).", reservation.Id, reservation.GuestName);

            return (true, "Reservation updated.", MapToDto(reservation));
        }

        public async Task<(bool Success, string Message, ReservationDto? Data)> VerifyPaymentAsync(int id)
        {
            var reservation = await _context.Reservations
                .Include(r => r.Room)
                .Include(r => r.ReservationServices)
                    .ThenInclude(rs => rs.HotelService)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (reservation == null)
            {
                return (false, "Reservation not found.", null);
            }

            reservation.PaymentStatus = "Paid (Verified)";
            await _context.SaveChangesAsync();

            _logger.LogInformation("Payment verified for reservation #{Id} ({Guest}).", reservation.Id, reservation.GuestName);
            return (true, "Payment verified.", MapToDto(reservation));
        }

        public async Task<(bool Success, string Message, ReservationDto? Data)> RejectPaymentAsync(int id)
        {
            var reservation = await _context.Reservations
                .Include(r => r.Room)
                .Include(r => r.ReservationServices)
                    .ThenInclude(rs => rs.HotelService)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (reservation == null)
            {
                return (false, "Reservation not found.", null);
            }

            reservation.PaymentStatus = "Rejected (Unpaid)";
            await _context.SaveChangesAsync();

            _logger.LogInformation("Payment rejected for reservation #{Id} ({Guest}).", reservation.Id, reservation.GuestName);
            return (true, "Payment rejected.", MapToDto(reservation));
        }

        public async Task<(bool Success, string Message, ReservationDto? Data)> CheckOutAsync(int id)
        {
            var reservation = await _context.Reservations
                .Include(r => r.Room)
                .Include(r => r.ReservationServices)
                    .ThenInclude(rs => rs.HotelService)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (reservation == null)
            {
                return (false, "Reservation not found.", null);
            }

            reservation.StayStatus = "Departed";
            if (reservation.Room != null)
            {
                reservation.Room.Status = RoomStatus.Cleaning;
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Checked out guest {Guest} from Room #{RoomNumber}.",
                reservation.GuestName, reservation.Room?.RoomNumber);

            return (true, "Guest checked out. Room set to Cleaning.", MapToDto(reservation));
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

            if (reservation.Room != null && reservation.StayStatus == "Active")
            {
                reservation.Room.Status = RoomStatus.Available;
            }

            _context.Reservations.Remove(reservation);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Deleted reservation #{Id} ({Guest}).", id, reservation.GuestName);
            return (true, "Reservation deleted.");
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
                ArrivesToday = reservations.Count(r => r.CheckIn.Date == today && r.StayStatus == "Active"),
                DeparturesToday = reservations.Count(r => r.CheckOut.Date == today),
                PendingPayments = reservations.Count(r => r.PaymentStatus.Contains("Pending")),
                TotalRevenue = reservations.Where(r => r.PaymentStatus.Contains("Paid")).Sum(r => r.TotalPrice),
                RoomBreakdown = breakdown
            };
        }

        private async Task CancelExpiredNoShowsAsync()
        {
            var cutoffDate = DateTime.Today.AddDays(-7);
            var expired = await _context.Reservations
                .Include(r => r.Room)
                .Where(r => r.StayStatus == "Active"
                         && r.PaymentStatus == "Pending Verification"
                         && r.CheckIn.Date < cutoffDate)
                .ToListAsync();

            if (expired.Count == 0) return;

            foreach (var reservation in expired)
            {
                reservation.StayStatus = "Cancelled";
                if (reservation.Room != null && reservation.Room.Status == RoomStatus.Occupied)
                {
                    reservation.Room.Status = RoomStatus.Available;
                }
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Auto-cancelled {Count} reservation(s) where guest did not appear within 7 days.", expired.Count);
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
            PaymentStatus = r.PaymentStatus,
            StayStatus = r.StayStatus,
            SelectedServices = r.ReservationServices
                .Where(rs => rs.HotelService != null)
                .Select(rs => rs.HotelService!.Name)
                .ToList()
        };
    }
}
