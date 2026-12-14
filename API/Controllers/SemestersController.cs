using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using API.DTOs;
using Entities;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    // Okuma personele açık (Student hariç); yazma RequireAdmin override eder. (Denetim: SEC-03)
    [Authorize(Policy = "InstructorPortal")]
    public class SemestersController : ControllerBase
    {
        private readonly ISemesterService _service;

        public SemestersController(ISemesterService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<SemesterDto>>> GetAll()
        {
            var items = await _service.GetAllAsync();
            return Ok(items.Select(s => s.ToDto()));
        }

        [HttpGet("active")]
        public async Task<ActionResult<SemesterDto>> GetActive()
        {
            var item = await _service.GetActiveAsync();
            if (item == null) return NotFound(new { message = "Aktif dönem bulunamadı." });
            return Ok(item.ToDto());
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<SemesterDto>> GetById(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null) return NotFound(new { message = $"Id {id} ile dönem bulunamadı." });
            return Ok(item.ToDto());
        }

        [HttpPost]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<SemesterDto>> Create([FromBody] SemesterCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var entity = new Semester();
            entity.UpdateFromDto(dto);
            var created = await _service.CreateAsync(entity);
            var result = created.ToDto();
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut("{id}")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<SemesterDto>> Update(int id, [FromBody] SemesterCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var entity = new Semester();
                entity.UpdateFromDto(dto);
                var updated = await _service.UpdateAsync(id, entity);
                return Ok(updated.ToDto());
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
    }
}
