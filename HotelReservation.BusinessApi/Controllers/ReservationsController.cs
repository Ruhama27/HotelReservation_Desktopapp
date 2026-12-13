using HotelReservation.BusinessApi.DTOs;
using HotelReservation.BusinessApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.BusinessApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReservationsController : ControllerBase
    {
        private readonly IReservationService _reservationService;

        public ReservationsController(IReservationService reservationService)
        {
            _reservationService = reservationService;
        }

        [HttpGet]
        public async Task<ActionResult<List<ReservationDto>>> GetAll([FromQuery] string? search = null)
        {
            return Ok(await _reservationService.GetAllAsync(search));
        }

        [HttpGet("summary")]
        public async Task<ActionResult<DashboardSummaryDto>> GetSummary()
        {
            return Ok(await _reservationService.GetSummaryAsync());
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ReservationDto>> GetById(int id)
        {
            var item = await _reservationService.GetByIdAsync(id);
            return item == null ? NotFound(new { message = "Reservation not found." }) : Ok(item);
        }

        [HttpPost]
        public async Task<ActionResult<ReservationDto>> Create([FromBody] CreateReservationDto dto)
        {
            var (success, message, data) = await _reservationService.CreateAsync(dto);
            if (!success)
            {
                return BadRequest(new { message });
            }
            return CreatedAtAction(nameof(GetById), new { id = data!.Id }, data);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<ReservationDto>> Update(int id, [FromBody] UpdateReservationDto dto)
        {
            var (success, message, data) = await _reservationService.UpdateAsync(id, dto);
            if (!success)
            {
                return NotFound(new { message });
            }
            return Ok(data);
        }

        [HttpPatch("{id:int}/verify-payment")]
        public async Task<ActionResult<ReservationDto>> VerifyPayment(int id)
        {
            var (success, message, data) = await _reservationService.VerifyPaymentAsync(id);
            if (!success)
            {
                return message.Contains("not found", StringComparison.OrdinalIgnoreCase)
                    ? NotFound(new { message })
                    : BadRequest(new { message });
            }
            return Ok(data);
        }

        [HttpPatch("{id:int}/reject-payment")]
        public async Task<ActionResult<ReservationDto>> RejectPayment(int id)
        {
            var (success, message, data) = await _reservationService.RejectPaymentAsync(id);
            if (!success)
            {
                return message.Contains("not found", StringComparison.OrdinalIgnoreCase)
                    ? NotFound(new { message })
                    : BadRequest(new { message });
            }
            return Ok(data);
        }

        [HttpPatch("{id:int}/checkin")]
        public async Task<ActionResult<ReservationDto>> CheckIn(int id)
        {
            var (success, message, data) = await _reservationService.CheckInAsync(id);
            if (!success)
            {
                return message.Contains("not found", StringComparison.OrdinalIgnoreCase)
                    ? NotFound(new { message })
                    : BadRequest(new { message });
            }
            return Ok(data);
        }

        [HttpPatch("{id:int}/checkout")]
        public async Task<ActionResult<ReservationDto>> CheckOut(int id)
        {
            var (success, message, data) = await _reservationService.CheckOutAsync(id);
            if (!success)
            {
                return message.Contains("not found", StringComparison.OrdinalIgnoreCase)
                    ? NotFound(new { message })
                    : BadRequest(new { message });
            }
            return Ok(data);
        }

        [HttpPatch("{id:int}/cancel")]
        public async Task<ActionResult<ReservationDto>> Cancel(int id)
        {
            var (success, message, data) = await _reservationService.CancelAsync(id);
            if (!success)
            {
                return message.Contains("not found", StringComparison.OrdinalIgnoreCase)
                    ? NotFound(new { message })
                    : BadRequest(new { message });
            }
            return Ok(data);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var (success, message) = await _reservationService.DeleteAsync(id);
            if (!success)
            {
                return message.Contains("not found", StringComparison.OrdinalIgnoreCase)
                    ? NotFound(new { message })
                    : BadRequest(new { message });
            }
            return Ok(new { success = true, message });
        }
    }
}
