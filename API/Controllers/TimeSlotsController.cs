using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using API.DTOs;
using Entities;
using Entities.Enums;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/time-slots")]
    [Route("api/[controller]")] // BUG #7: /api/timeslots da çalışsın — frontend tutarlılığı için
    // Okuma personele açık (Student hariç); yazma RequireAdmin override eder. (Denetim: SEC-03)
    [Authorize(Policy = "InstructorPortal")]
    public class TimeSlotsController : ControllerBase
    {
        private readonly ITimeSlotService _service;

        public TimeSlotsController(ITimeSlotService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<TimeSlotDto>>> GetAll()
        {
            var items = await _service.GetAllAsync();
            return Ok(items.Select(t => t.ToDto()));
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<TimeSlotDto>> GetById(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null) return NotFound(new { message = $"Id {id} ile zaman dilimi bulunamadı." });
            return Ok(item.ToDto());
        }

        [HttpPost]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<TimeSlotDto>> Create([FromBody] TimeSlotCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var entity = new TimeSlot();
            entity.UpdateFromDto(dto);
            var created = await _service.CreateAsync(entity);
            var result = created.ToDto();
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut("{id}")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<TimeSlotDto>> Update(int id, [FromBody] TimeSlotCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var entity = new TimeSlot();
                entity.UpdateFromDto(dto);
                var updated = await _service.UpdateAsync(id, entity);
                return Ok(updated.ToDto());
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult> Delete(int id)
        {
            try
            {
                await _service.DeleteAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
        }

        [HttpPost("bulk-create")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<IEnumerable<TimeSlotDto>>> BulkCreate([FromBody] IEnumerable<TimeSlotCreateDto> dtos)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var entities = dtos.Select(d =>
                {
                    var ts = new TimeSlot();
                    ts.UpdateFromDto(d);
                    return ts;
                });

                var created = await _service.BulkCreateAsync(entities);
                return Ok(created.Select(c => c.ToDto()));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
