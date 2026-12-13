using HotelReservation.BusinessApi.DTOs;
using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.BusinessApi.Services
{
    public class UserService : IUserService
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly ILogger<UserService> _logger;

        public UserService(AppDbContext context, IPasswordHasher<User> passwordHasher, ILogger<UserService> logger)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _logger = logger;
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
        {
            var existing = await _context.Users.FirstOrDefaultAsync(u => u.Username == dto.Username.Trim());
            if (existing != null)
            {
                _logger.LogWarning("Registration rejected: duplicate username {Username}", dto.Username);
                return new AuthResponseDto { Success = false, Message = "Username already exists." };
            }

            var user = new User
            {
                Username = dto.Username.Trim(),
                Role = "Staff",
                CreatedAt = DateTime.UtcNow,
                Profile = new UserProfile
                {
                    FullName = string.IsNullOrWhiteSpace(dto.FullName) ? dto.Username.Trim() : dto.FullName.Trim(),
                    PhoneNumber = dto.PhoneNumber.Trim(),
                    Email = dto.Email.Trim()
                }
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Registered new user {Username}", user.Username);
            return new AuthResponseDto
            {
                Success = true,
                Message = "User registered successfully.",
                Username = user.Username,
                Role = user.Role
            };
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == dto.Username.Trim());
            if (user == null)
            {
                _logger.LogWarning("Login failed: unknown username {Username}", dto.Username);
                return new AuthResponseDto { Success = false, Message = "Invalid username or password." };
            }

            var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
            if (result == PasswordVerificationResult.Failed)
            {
                _logger.LogWarning("Login failed: wrong password for {Username}", dto.Username);
                return new AuthResponseDto { Success = false, Message = "Invalid username or password." };
            }

            _logger.LogInformation("User {Username} logged in.", user.Username);
            return new AuthResponseDto
            {
                Success = true,
                Message = "Authenticated.",
                Username = user.Username,
                Role = user.Role
            };
        }

        public async Task<AuthResponseDto> ChangePasswordAsync(ChangePasswordDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == dto.Username.Trim());
            if (user == null)
            {
                return new AuthResponseDto { Success = false, Message = "User not found." };
            }

            var verify = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.CurrentPassword);
            if (verify == PasswordVerificationResult.Failed)
            {
                return new AuthResponseDto { Success = false, Message = "Current password is incorrect." };
            }

            user.PasswordHash = _passwordHasher.HashPassword(user, dto.NewPassword);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Password changed for user {Username}", user.Username);
            return new AuthResponseDto { Success = true, Message = "Password updated successfully.", Username = user.Username, Role = user.Role };
        }

        public async Task<List<UserDto>> GetAllAsync()
        {
            return await _context.Users
                .Include(u => u.Profile)
                .OrderBy(u => u.Id)
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    Username = u.Username,
                    Role = u.Role,
                    FullName = u.Profile != null ? u.Profile.FullName : u.Username,
                    Email = u.Profile != null ? u.Profile.Email : string.Empty,
                    PhoneNumber = u.Profile != null ? u.Profile.PhoneNumber : string.Empty,
                    CreatedAt = u.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<UserDto?> GetByUsernameAsync(string username)
        {
            var user = await _context.Users
                .AsNoTracking()
                .Include(u => u.Profile)
                .FirstOrDefaultAsync(u => u.Username == username.Trim());

            if (user == null) return null;

            return new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                Role = user.Role,
                FullName = user.Profile != null ? user.Profile.FullName : user.Username,
                Email = user.Profile != null ? user.Profile.Email : string.Empty,
                PhoneNumber = user.Profile != null ? user.Profile.PhoneNumber : string.Empty,
                CreatedAt = user.CreatedAt
            };
        }

        public async Task<(bool Success, string Message, UserDto? Data)> UpdateProfileAsync(UpdateProfileDto dto)
        {
            var user = await _context.Users
                .Include(u => u.Profile)
                .FirstOrDefaultAsync(u => u.Username == dto.Username.Trim());

            if (user == null)
            {
                return (false, "User not found.", null);
            }

            if (user.Profile == null)
            {
                user.Profile = new UserProfile
                {
                    UserId = user.Id
                };
            }

            user.Profile.FullName = dto.FullName.Trim();
            user.Profile.PhoneNumber = dto.PhoneNumber.Trim();
            user.Profile.Email = dto.Email.Trim();

            await _context.SaveChangesAsync();
            _logger.LogInformation("Updated profile for user {Username}.", user.Username);

            return (true, "Profile updated successfully.", new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                Role = user.Role,
                FullName = user.Profile.FullName,
                Email = user.Profile.Email,
                PhoneNumber = user.Profile.PhoneNumber,
                CreatedAt = user.CreatedAt
            });
        }
    }
}
