using API.DTOs;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/academic-terms")]
    [Route("api/[controller]")]
    [Authorize]
    public class AcademicTermsController : ControllerBase
    {
        private readonly IAcademicTermService _service;

        public AcademicTermsController(IAcademicTermService service)
        {
            _service = service;
        }

        [HttpGet]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<IEnumerable<AcademicTermDto>>> GetAll()
        {
            var items = await _service.GetAllAsync();
            return Ok(items.Select(x => x.ToDto()));
        }

        [HttpGet("active")]
        public async Task<ActionResult<AcademicTermDto>> GetActive()
        {
            var item = await _service.GetActiveAsync();
            if (item == null)
                return NotFound(new { message = "Aktif akademik dönem bulunamadı." });
            return Ok(item.ToDto());
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<AcademicTermDto>> GetById(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null)
                return NotFound(new { message = "Akademik dönem bulunamadı." });
            return Ok(item.ToDto());
        }

        [HttpPost]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<AcademicTermDto>> Create([FromBody] AcademicTermCreateDto dto)
        {
            var entity = new AcademicTerm();
            entity.UpdateFromDto(dto);
            var created = await _service.CreateAsync(entity);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created.ToDto());
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<AcademicTermDto>> Update(int id, [FromBody] AcademicTermCreateDto dto)
        {
            var entity = new AcademicTerm();
            entity.UpdateFromDto(dto);
            var updated = await _service.UpdateAsync(id, entity);
            return Ok(updated.ToDto());
        }

        [HttpPost("{id:int}/clone")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<AcademicTermDto>> Clone(int id, [FromBody] AcademicTermCloneDto dto)
        {
            var cloned = await _service.CloneAsync(id, dto.NewName);
            return CreatedAtAction(nameof(GetById), new { id = cloned.Id }, cloned.ToDto());
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult> Delete(int id)
        {
            await _service.DeleteAsync(id);
            return NoContent();
        }
    }
}
