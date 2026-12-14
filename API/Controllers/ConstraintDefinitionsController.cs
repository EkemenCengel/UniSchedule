using API.DTOs;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/constraint-definitions")]
    [Route("api/[controller]")]
    [Authorize]
    public class ConstraintDefinitionsController : ControllerBase
    {
        private readonly IConstraintDefinitionService _service;

        public ConstraintDefinitionsController(IConstraintDefinitionService service)
        {
            _service = service;
        }

        [HttpGet]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<IEnumerable<ConstraintDefinitionDto>>> GetAll()
        {
            var items = await _service.GetAllAsync();
            return Ok(items.Select(x => x.ToDto()));
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<ConstraintDefinitionDto>> GetById(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null)
                return NotFound(new { message = "Kısıt tanımı bulunamadı." });
            return Ok(item.ToDto());
        }

        [HttpPost]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<ConstraintDefinitionDto>> Create([FromBody] ConstraintDefinitionCreateDto dto)
        {
            var entity = new ConstraintDefinition();
            entity.UpdateFromDto(dto);
            var created = await _service.CreateAsync(entity);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created.ToDto());
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<ConstraintDefinitionDto>> Update(int id, [FromBody] ConstraintDefinitionCreateDto dto)
        {
            var entity = new ConstraintDefinition();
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
