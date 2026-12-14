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
    public class UniversitiesController : ControllerBase
    {
        private readonly IUniversityService _service;

        public UniversitiesController(IUniversityService service)
        {
            _service = service;
        }

        [HttpGet]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<IEnumerable<UniversityDto>>> GetAll()
        {
            var items = await _service.GetAllAsync();
            return Ok(items.Select(x => x.ToDto()));
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<UniversityDto>> GetById(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null)
                return NotFound(new { message = "Üniversite bulunamadı." });
            return Ok(item.ToDto());
        }

        [HttpPost]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<UniversityDto>> Create([FromBody] UniversityCreateDto dto)
        {
            var entity = new University();
            entity.UpdateFromDto(dto);
            var created = await _service.CreateAsync(entity);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created.ToDto());
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<UniversityDto>> Update(int id, [FromBody] UniversityCreateDto dto)
        {
            var entity = new University();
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
