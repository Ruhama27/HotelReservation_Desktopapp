using HotelReservation.BusinessApi.DTOs;
using HotelReservation.BusinessApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.BusinessApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ServicesController : ControllerBase
    {
        private readonly IServiceCatalogService _serviceCatalog;

        public ServicesController(IServiceCatalogService serviceCatalog)
        {
            _serviceCatalog = serviceCatalog;
        }

        [HttpGet]
        public async Task<ActionResult<List<ServiceDto>>> GetAll()
        {
            return Ok(await _serviceCatalog.GetAllAsync());
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ServiceDto>> GetById(int id)
        {
            var svc = await _serviceCatalog.GetByIdAsync(id);
            return svc == null ? NotFound(new { message = "Service not found." }) : Ok(svc);
        }

        [HttpPost]
        public async Task<ActionResult<ServiceDto>> Create([FromBody] CreateServiceDto dto)
        {
            var (success, message, data) = await _serviceCatalog.CreateAsync(dto);
            if (!success)
            {
                return Conflict(new { message });
            }
            return CreatedAtAction(nameof(GetById), new { id = data!.Id }, data);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<ServiceDto>> Update(int id, [FromBody] UpdateServiceDto dto)
        {
            var (success, message, data) = await _serviceCatalog.UpdateAsync(id, dto);
            if (!success)
            {
                return NotFound(new { message });
            }
            return Ok(data);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var (success, message) = await _serviceCatalog.DeleteAsync(id);
            if (!success)
            {
                return NotFound(new { message });
            }
            return Ok(new { success = true, message });
        }
    }
}
