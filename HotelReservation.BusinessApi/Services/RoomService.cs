using HotelReservation.BusinessApi.DTOs;
using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.BusinessApi.Services
{
    public class RoomService : IRoomService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<RoomService> _logger;

        public RoomService(AppDbContext context, ILogger<RoomService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<RoomDto>> GetAllAsync(string? roomType = null, string? status = null)
        {
            IQueryable<Room> query = _context.Rooms.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(roomType))
            {
                string typeFilter = roomType.Trim();
                query = query.Where(r => r.RoomType.Contains(typeFilter));
            }

            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<RoomStatus>(status, true, out var parsedStatus))
            {
                query = query.Where(r => r.Status == parsedStatus);
            }

            return await query
                .OrderBy(r => r.RoomNumber)
                .Select(r => new RoomDto
                {
                    Id = r.Id,
                    RoomNumber = r.RoomNumber,
                    RoomType = r.RoomType,
                    NightlyRate = r.NightlyRate,
                    Status = r.Status.ToString()
                })
                .ToListAsync();
        }

        public async Task<RoomDto?> GetByIdAsync(int id)
        {
            var room = await _context.Rooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            return room == null ? null : MapToDto(room);
        }

        public async Task<(bool Success, string Message, RoomDto? Data)> CreateAsync(CreateRoomDto dto)
        {
            if (await _context.Rooms.AnyAsync(r => r.RoomNumber == dto.RoomNumber.Trim()))
            {
                return (false, $"Room #{dto.RoomNumber} already exists.", null);
            }

            if (!Enum.TryParse<RoomStatus>(dto.Status, true, out var parsedStatus))
            {
                parsedStatus = RoomStatus.Available;
            }

            var room = new Room
            {
                RoomNumber = dto.RoomNumber.Trim(),
                RoomType = dto.RoomType.Trim(),
                NightlyRate = dto.NightlyRate,
                Status = parsedStatus
            };

            _context.Rooms.Add(room);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Created room #{RoomNumber} ({RoomType})", room.RoomNumber, room.RoomType);
            return (true, "Room created successfully.", MapToDto(room));
        }

        public async Task<(bool Success, string Message, RoomDto? Data)> UpdateAsync(int id, UpdateRoomDto dto)
        {
            var room = await _context.Rooms.FirstOrDefaultAsync(r => r.Id == id);
            if (room == null)
            {
                return (false, "Room not found.", null);
            }

            if (!Enum.TryParse<RoomStatus>(dto.Status, true, out var parsedStatus))
            {
                return (false, $"Invalid status '{dto.Status}'.", null);
            }

            room.RoomType = dto.RoomType.Trim();
            room.NightlyRate = dto.NightlyRate;
            room.Status = parsedStatus;

            await _context.SaveChangesAsync();
            _logger.LogInformation("Updated room #{RoomNumber}: rate={Rate}, status={Status}",
                room.RoomNumber, room.NightlyRate, room.Status);

            return (true, "Room updated.", MapToDto(room));
        }

        public async Task<(bool Success, string Message)> MakeAvailableByNumberAsync(string roomNumber)
        {
            var room = await _context.Rooms.FirstOrDefaultAsync(r => r.RoomNumber == roomNumber.Trim());
            if (room == null)
            {
                return (false, $"Room #{roomNumber} not found.");
            }

            if (room.Status == RoomStatus.Occupied)
            {
                return (false, $"Room #{room.RoomNumber} is currently Occupied and cannot be marked Available.");
            }

            if (room.Status != RoomStatus.Cleaning)
            {
                return (false, $"Only rooms in Cleaning status can be marked Available (Room #{room.RoomNumber} is {room.Status}).");
            }

            bool hasActiveCheckIn = await _context.Reservations
                .AnyAsync(r => r.RoomId == room.Id && r.StayStatus == StayStatus.CheckedIn);

            if (hasActiveCheckIn)
            {
                return (false, $"Room #{room.RoomNumber} has an active checked-in guest and cannot be marked Available.");
            }

            room.Status = RoomStatus.Available;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Room #{RoomNumber} marked Available after cleaning.", room.RoomNumber);
            return (true, $"Room #{room.RoomNumber} is now Available.");
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            var room = await _context.Rooms
                .Include(r => r.Reservations)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (room == null)
            {
                return (false, "Room not found.");
            }

            if (room.Reservations.Any())
            {
                return (false, "Cannot delete a room that has reservation history.");
            }

            _context.Rooms.Remove(room);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Deleted room #{RoomNumber}.", room.RoomNumber);
            return (true, "Room deleted.");
        }

        private static RoomDto MapToDto(Room room) => new()
        {
            Id = room.Id,
            RoomNumber = room.RoomNumber,
            RoomType = room.RoomType,
            NightlyRate = room.NightlyRate,
            Status = room.Status.ToString()
        };
    }
}
