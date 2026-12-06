using HotelReservation.BusinessApi.DTOs;

namespace HotelReservation.BusinessApi.Services
{
    public interface IRoomService
    {
        Task<List<RoomDto>> GetAllAsync(string? roomType = null, string? status = null);
        Task<RoomDto?> GetByIdAsync(int id);
        Task<(bool Success, string Message, RoomDto? Data)> CreateAsync(CreateRoomDto dto);
        Task<(bool Success, string Message, RoomDto? Data)> UpdateAsync(int id, UpdateRoomDto dto);
        Task<(bool Success, string Message)> MakeAvailableByNumberAsync(string roomNumber);
        Task<(bool Success, string Message)> DeleteAsync(int id);
    }
}
