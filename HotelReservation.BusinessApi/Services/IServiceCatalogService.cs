using HotelReservation.BusinessApi.DTOs;

namespace HotelReservation.BusinessApi.Services
{
    public interface IServiceCatalogService
    {
        Task<List<ServiceDto>> GetAllAsync();
        Task<ServiceDto?> GetByIdAsync(int id);
        Task<(bool Success, string Message, ServiceDto? Data)> CreateAsync(CreateServiceDto dto);
        Task<(bool Success, string Message, ServiceDto? Data)> UpdateAsync(int id, UpdateServiceDto dto);
        Task<(bool Success, string Message)> DeleteAsync(int id);
    }
}
