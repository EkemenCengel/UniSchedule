using API.DTOs;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CurriculaController : ControllerBase
    {
        private readonly ICurriculumService _service;

        public CurriculaController(ICurriculumService service)
        {
            _service = service;
        }

        [HttpGet]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<IEnumerable<CurriculumDto>>> GetAll([FromQuery] int? programId)
        {
            var items = programId.HasValue
                ? await _service.GetByProgramAsync(programId.Value)
                : await _service.GetAllAsync();
            return Ok(items.Select(x => x.ToDto()));
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<CurriculumDto>> GetById(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null)
                return NotFound(new { message = "Müfredat bulunamadı." });
            return Ok(item.ToDto());
        }

        [HttpPost]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<CurriculumDto>> Create([FromBody] CurriculumCreateDto dto)
        {
            var entity = new Curriculum();
            entity.UpdateFromDto(dto);
            var created = await _service.CreateAsync(entity);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created.ToDto());
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<CurriculumDto>> Update(int id, [FromBody] CurriculumCreateDto dto)
        {
            var entity = new Curriculum();
            entity.UpdateFromDto(dto);
            var updated = await _service.UpdateAsync(id, entity);
            return Ok(updated.ToDto());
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
