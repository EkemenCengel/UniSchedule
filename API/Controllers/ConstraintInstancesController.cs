using API.DTOs;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/constraint-instances")]
    [Route("api/[controller]")]
    [Authorize]
    public class ConstraintInstancesController : ControllerBase
    {
        private readonly IConstraintInstanceService _service;

        public ConstraintInstancesController(IConstraintInstanceService service)
        {
            _service = service;
        }

        [HttpGet]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<IEnumerable<ConstraintInstanceDto>>> GetAll([FromQuery] int? termId)
        {
            var items = termId.HasValue
                ? await _service.GetByTermAsync(termId.Value)
                : await _service.GetAllAsync();
            return Ok(items.Select(x => x.ToDto()));
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<ConstraintInstanceDto>> GetById(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null)
                return NotFound(new { message = "Kısıt örneği bulunamadı." });
            return Ok(item.ToDto());
        }

        [HttpPost]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<ConstraintInstanceDto>> Create([FromBody] ConstraintInstanceCreateDto dto)
        {
            var entity = new ConstraintInstance
            {
                DefinitionId = dto.DefinitionId,
                TermId = dto.TermId,
                ScopeEntityId = dto.ScopeEntityId,
                OverrideType = dto.OverrideType,
                OverrideWeight = dto.OverrideWeight,
                IsActive = dto.IsActive
            };

            var parameters = dto.Parameters.Select(p => new ConstraintParam
            {
                ParamKey = p.ParamKey,
                ParamValue = p.ParamValue
            });

            var created = await _service.CreateWithParametersAsync(entity, parameters); // atomik

            var full = await _service.GetByIdAsync(created.Id);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, full!.ToDto());
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<ConstraintInstanceDto>> Update(int id, [FromBody] ConstraintInstanceUpdateDto dto)
        {
            var entity = new ConstraintInstance();
            entity.UpdateFromDto(dto);
            var updated = await _service.UpdateAsync(id, entity);
            var full = await _service.GetByIdAsync(updated.Id);
            return Ok(full!.ToDto());
        }

        [HttpPost("{id:int}/toggle")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult> Toggle(int id)
        {
            await _service.ToggleActiveAsync(id);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult> Delete(int id)
        {
            await _service.DeleteAsync(id);
            return NoContent();
        }
    }
}
