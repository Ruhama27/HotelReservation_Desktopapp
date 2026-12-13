using HotelReservation.BusinessApi.DTOs;
using HotelReservation.BusinessApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.BusinessApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RoomsController : ControllerBase
    {
        private readonly IRoomService _roomService;

        public RoomsController(IRoomService roomService)
        {
            _roomService = roomService;
        }

        [HttpGet]
        public async Task<ActionResult<List<RoomDto>>> GetAll([FromQuery] string? type = null, [FromQuery] string? status = null)
        {
            return Ok(await _roomService.GetAllAsync(type, status));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<RoomDto>> GetById(int id)
        {
            var room = await _roomService.GetByIdAsync(id);
            return room == null ? NotFound(new { message = "Room not found." }) : Ok(room);
        }

        [HttpPost]
        public async Task<ActionResult<RoomDto>> Create([FromBody] CreateRoomDto dto)
        {
            var (success, message, data) = await _roomService.CreateAsync(dto);
            if (!success)
            {
                return Conflict(new { message });
            }
            return CreatedAtAction(nameof(GetById), new { id = data!.Id }, data);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<RoomDto>> Update(int id, [FromBody] UpdateRoomDto dto)
        {
            var (success, message, data) = await _roomService.UpdateAsync(id, dto);
            if (!success)
            {
                return message.Contains("not found", StringComparison.OrdinalIgnoreCase)
                    ? NotFound(new { message })
                    : BadRequest(new { message });
            }
            return Ok(data);
        }

        [HttpPatch("{roomNumber}/available")]
        public async Task<IActionResult> MakeAvailable(string roomNumber)
        {
            var (success, message) = await _roomService.MakeAvailableByNumberAsync(roomNumber);
            if (!success)
            {
                return message.Contains("not found", StringComparison.OrdinalIgnoreCase)
                    ? NotFound(new { message })
                    : BadRequest(new { message });
            }
            return Ok(new { success = true, message });
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var (success, message) = await _roomService.DeleteAsync(id);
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
