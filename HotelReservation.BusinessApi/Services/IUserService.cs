using HotelReservation.BusinessApi.DTOs;

namespace HotelReservation.BusinessApi.Services
{
    public interface IUserService
    {
        Task<AuthResponseDto> RegisterAsync(RegisterDto dto);
        Task<AuthResponseDto> LoginAsync(LoginDto dto);
        Task<AuthResponseDto> ChangePasswordAsync(ChangePasswordDto dto);
        Task<List<UserDto>> GetAllAsync();
        Task<UserDto?> GetByUsernameAsync(string username);
        Task<(bool Success, string Message, UserDto? Data)> UpdateProfileAsync(UpdateProfileDto dto);
    }
}
