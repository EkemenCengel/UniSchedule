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
    public class ConstraintsController : ControllerBase
    {
        private readonly IConstraintService _constraintService;
        private readonly IConstraintSettingService _settingService;

        public ConstraintsController(IConstraintService constraintService, IConstraintSettingService settingService)
        {
            _constraintService = constraintService;
            _settingService = settingService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<ConstraintDto>>> GetAll()
        {
            var items = await _constraintService.GetAllAsync();
            return Ok(items.Select(c => c.ToDto()));
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ConstraintDto>> GetById(int id)
        {
            var item = await _constraintService.GetByIdAsync(id);
            if (item == null) return NotFound(new { message = $"Id {id} ile kısıt bulunamadı." });
            return Ok(item.ToDto());
        }

        [HttpPost]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<ConstraintDto>> Create([FromBody] ConstraintCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var entity = new Constraint();
            entity.UpdateFromDto(dto);
            var created = await _constraintService.CreateAsync(entity);
            var result = created.ToDto();
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut("{id}")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<ConstraintDto>> Update(int id, [FromBody] ConstraintCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var entity = new Constraint();
                entity.UpdateFromDto(dto);
                var updated = await _constraintService.UpdateAsync(id, entity);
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
                await _constraintService.DeleteAsync(id);
                return NoContent();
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

        // --- Settings ---
        [HttpGet("settings")]
        public async Task<ActionResult<ConstraintSettingDto>> GetSettings([FromQuery] int semesterId)
        {
            if (semesterId == 0) return BadRequest(new { message = "semesterId parametresi gereklidir." });
            var setting = await _settingService.GetBySemesterIdAsync(semesterId);
            if (setting == null) return NotFound(new { message = "Ayar bulunamadı." });
            return Ok(setting.ToDto());
        }

        [HttpPut("settings")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<ConstraintSettingDto>> UpsertSettings([FromBody] ConstraintSettingCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var entity = new ConstraintSetting();
            entity.UpdateFromDto(dto);
            var saved = await _settingService.UpsertAsync(entity);
            return Ok(saved.ToDto());
        }
    }
}
