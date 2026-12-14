using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using API.DTOs;
using API.Security;
using Entities;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    // Okuma uçları personele açık, Student hariç (oda/derslik bilgisi öğrenciyi ilgilendirmez).
    // Yazma uçları kendi RequireAdmin policy'leriyle override eder. (Kalite denetimi: SEC-03)
    [Authorize(Policy = "InstructorPortal")]
    public class RoomsController : ControllerBase
    {
        private readonly IRoomService _roomService;

        public RoomsController(IRoomService roomService)
        {
            _roomService = roomService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<RoomDto>>> GetAll()
        {
            var items = await _roomService.GetAllAsync();
            return Ok(items.Select(r => r.ToDto()));
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<RoomDto>> GetById(int id)
        {
            var item = await _roomService.GetByIdAsync(id);
            if (item == null) return NotFound(new { message = $"Id {id} ile derslik bulunamadı." });
            return Ok(item.ToDto());
        }

        [HttpPost]
        [Authorize(Policy = "RequireAdmin")]
        [AuditLog("Room", "create")]
        public async Task<ActionResult<RoomDto>> Create([FromBody] RoomCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var entity = new Room();
            entity.UpdateFromDto(dto);
            var created = await _roomService.CreateAsync(entity);
            var result = created.ToDto();
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut("{id}")]
        [Authorize(Policy = "RequireAdmin")]
        [AuditLog("Room", "update")]
        public async Task<ActionResult<RoomDto>> Update(int id, [FromBody] RoomCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var entity = new Room();
                entity.UpdateFromDto(dto);
                var updated = await _roomService.UpdateAsync(id, entity);
                return Ok(updated.ToDto());
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Policy = "RequireAdmin")]
        [AuditLog("Room", "delete", "Warning")]
        public async Task<ActionResult> Delete(int id)
        {
            try
            {
                await _roomService.DeleteAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }
    }
}
