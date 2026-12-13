using HotelReservation.BusinessApi.DTOs;

namespace HotelReservation.BusinessApi.Services
{
    public interface IReservationService
    {
        Task<List<ReservationDto>> GetAllAsync(string? search = null);
        Task<ReservationDto?> GetByIdAsync(int id);
        Task<(bool Success, string Message, ReservationDto? Data)> CreateAsync(CreateReservationDto dto);
        Task<(bool Success, string Message, ReservationDto? Data)> UpdateAsync(int id, UpdateReservationDto dto);
        Task<(bool Success, string Message, ReservationDto? Data)> VerifyPaymentAsync(int id);
        Task<(bool Success, string Message, ReservationDto? Data)> RejectPaymentAsync(int id);
        Task<(bool Success, string Message, ReservationDto? Data)> CheckInAsync(int id);
        Task<(bool Success, string Message, ReservationDto? Data)> CheckOutAsync(int id);
        Task<(bool Success, string Message, ReservationDto? Data)> CancelAsync(int id);
        Task<(bool Success, string Message)> DeleteAsync(int id);
        Task<DashboardSummaryDto> GetSummaryAsync();
    }
}
