using HotelReservation.BusinessApi.DTOs;
using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.BusinessApi.Services
{
    public class ServiceCatalogService : IServiceCatalogService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<ServiceCatalogService> _logger;

        public ServiceCatalogService(AppDbContext context, ILogger<ServiceCatalogService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<ServiceDto>> GetAllAsync()
        {
            return await _context.Services
                .AsNoTracking()
                .OrderBy(s => s.Id)
                .Select(s => new ServiceDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    Price = s.Price,
                    IsAvailable = s.IsAvailable
                })
                .ToListAsync();
        }

        public async Task<ServiceDto?> GetByIdAsync(int id)
        {
            var svc = await _context.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
            return svc == null ? null : new ServiceDto
            {
                Id = svc.Id,
                Name = svc.Name,
                Price = svc.Price,
                IsAvailable = svc.IsAvailable
            };
        }

        public async Task<(bool Success, string Message, ServiceDto? Data)> CreateAsync(CreateServiceDto dto)
        {
            if (await _context.Services.AnyAsync(s => s.Name == dto.Name.Trim()))
            {
                return (false, $"Service '{dto.Name}' already exists.", null);
            }

            var svc = new HotelService
            {
                Name = dto.Name.Trim(),
                Price = dto.Price,
                IsAvailable = dto.IsAvailable
            };

            _context.Services.Add(svc);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Created hotel service {Name} ({Price} ETB)", svc.Name, svc.Price);
            return (true, "Service created.", new ServiceDto
            {
                Id = svc.Id,
                Name = svc.Name,
                Price = svc.Price,
                IsAvailable = svc.IsAvailable
            });
        }

        public async Task<(bool Success, string Message, ServiceDto? Data)> UpdateAsync(int id, UpdateServiceDto dto)
        {
            var svc = await _context.Services.FirstOrDefaultAsync(s => s.Id == id);
            if (svc == null)
            {
                return (false, "Service not found.", null);
            }

            svc.Name = dto.Name.Trim();
            svc.Price = dto.Price;
            svc.IsAvailable = dto.IsAvailable;

            await _context.SaveChangesAsync();
            _logger.LogInformation("Updated service {Name}: price={Price}, available={Available}",
                svc.Name, svc.Price, svc.IsAvailable);

            return (true, "Service updated.", new ServiceDto
            {
                Id = svc.Id,
                Name = svc.Name,
                Price = svc.Price,
                IsAvailable = svc.IsAvailable
            });
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            var svc = await _context.Services.FirstOrDefaultAsync(s => s.Id == id);
            if (svc == null)
            {
                return (false, "Service not found.");
            }

            _context.Services.Remove(svc);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Deleted service {Name}.", svc.Name);
            return (true, "Service deleted.");
        }
    }
}
