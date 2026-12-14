using API.DTOs;
using API.Security;
using Entities;
using Entities.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    // Okuma personele açık (Student hariç — öğretim elemanı PII'sını sızdırma); aksiyonların
    // kendi policy'leri (ManageAcademicData/ManageExamData/InstructorPortal) override eder. (Denetim: SEC-03)
    [Authorize(Policy = "InstructorPortal")]
    public class InstructorsController : ControllerBase
    {
        private readonly IInstructorService _instructorService;
        private readonly ICurrentUserContext _currentUser;
        private readonly IActivityLogService _audit;

        public InstructorsController(IInstructorService instructorService, ICurrentUserContext currentUser, IActivityLogService audit)
        {
            _instructorService = instructorService;
            _currentUser = currentUser;
            _audit = audit;
        }

        [HttpGet]
        // Model B: Asistan, gözetmen atayabilmek için öğretim üyesi listesine okuma erişimi ister.
        [Authorize(Policy = "ManageExamData")]
        public async Task<ActionResult<IEnumerable<InstructorDto>>> GetAll()
        {
            var items = await _instructorService.GetAllAsync();
            if (!_currentUser.IsCrossDepartmentScope() && _currentUser.DepartmentId.HasValue)
            {
                items = items.Where(x => x.DepartmentId == _currentUser.DepartmentId.Value);
            }
            return Ok(items.Select(i => i.ToDto()));
        }

        // Cross-dept scope helper
        private bool ShouldScopeToDepartment() =>
            !_currentUser.IsCrossDepartmentScope() && _currentUser.DepartmentId.HasValue;

        [HttpGet("{id:int}")]
        public async Task<ActionResult<InstructorDto>> GetById(int id)
        {
            if (_currentUser.IsInstructor() && _currentUser.InstructorId != id)
            {
                return Forbid();
            }

            var item = await _instructorService.GetByIdAsync(id);
            if (item == null) return NotFound(new { message = $"Instructor {id} was not found." });
            if (ShouldScopeToDepartment() && item.DepartmentId != _currentUser.DepartmentId)
            {
                return NotFound(new { message = $"Instructor {id} was not found." });
            }
            return Ok(item.ToDto());
        }

        [HttpPost]
        [Authorize(Policy = "ManageAcademicData")]
        [AuditLog("Instructor", "create")]
        public async Task<ActionResult<InstructorDto>> Create([FromBody] InstructorCreateDto dto)
        {
            // BUG fix: Önceden HİÇBİR cross-dept kontrolü yoktu — DC başka bölümün hocasını yaratabilirdi.
            if (ShouldScopeToDepartment() && dto.DepartmentId != _currentUser.DepartmentId)
            {
                await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Instructor", "create", null, dto.DepartmentId);
                return Forbid();
            }

            var entity = new Instructor();
            entity.UpdateFromDto(dto);
            var created = await _instructorService.CreateAsync(entity);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created.ToDto());
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        [AuditLog("Instructor", "update")]
        public async Task<ActionResult<InstructorDto>> Update(int id, [FromBody] InstructorCreateDto dto)
        {
            if (ShouldScopeToDepartment())
            {
                var existing = await _instructorService.GetByIdAsync(id);
                if (existing == null)
                    return NotFound(new { message = $"Instructor {id} was not found." });
                if (existing.DepartmentId != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Instructor", "update", id, existing.DepartmentId);
                    return NotFound(new { message = $"Instructor {id} was not found." });
                }
                if (dto.DepartmentId != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Instructor", "update", id, dto.DepartmentId);
                    return Forbid();
                }
            }

            var entity = new Instructor();
            entity.UpdateFromDto(dto);
            var updated = await _instructorService.UpdateAsync(id, entity);
            return Ok(updated.ToDto());
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        [AuditLog("Instructor", "delete", "Warning")]
        public async Task<ActionResult> Delete(int id)
        {
            if (ShouldScopeToDepartment())
            {
                var existing = await _instructorService.GetByIdAsync(id);
                if (existing == null)
                    return NotFound(new { message = $"Instructor {id} was not found." });
                if (existing.DepartmentId != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Instructor", "delete", id, existing.DepartmentId);
                    return NotFound(new { message = $"Instructor {id} was not found." });
                }
            }

            await _instructorService.DeleteAsync(id);
            return NoContent();
        }

        public record InstructorAvailabilityDto(int TimeSlotId, int SemesterId, AvailabilityStatus Status);

        [HttpGet("{id:int}/availability")]
        public async Task<ActionResult<IEnumerable<InstructorAvailabilityDto>>> GetAvailability(int id)
        {
            if (_currentUser.IsInstructor() && _currentUser.InstructorId != id)
            {
                return Forbid();
            }

            var list = await _instructorService.GetAvailabilityAsync(id);
            return Ok(list.Select(a => new InstructorAvailabilityDto(a.TimeSlotId, a.SemesterId, a.Status)));
        }

        [HttpPut("{id:int}/availability")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult> SetAvailability(int id, [FromBody] IEnumerable<InstructorAvailabilityDto> payload)
        {
            var slots = payload.Select(p => new InstructorAvailability
            {
                InstructorId = id,
                TimeSlotId = p.TimeSlotId,
                SemesterId = p.SemesterId,
                Status = p.Status
            });

            await _instructorService.SetAvailabilityAsync(id, slots);
            return NoContent();
        }

        [HttpGet("me/availability")]
        [Authorize(Policy = "InstructorPortal")]
        public async Task<ActionResult<IEnumerable<InstructorAvailabilityDto>>> GetMyAvailability()
        {
            if (!_currentUser.InstructorId.HasValue)
            {
                return BadRequest(new { message = "Mevcut kullanıcı bir öğretim elemanı profiline bağlı değil." });
            }

            var list = await _instructorService.GetAvailabilityAsync(_currentUser.InstructorId.Value);
            return Ok(list.Select(a => new InstructorAvailabilityDto(a.TimeSlotId, a.SemesterId, a.Status)));
        }

        [HttpPut("me/availability")]
        [Authorize(Policy = "InstructorPortal")]
        public async Task<ActionResult> SetMyAvailability([FromBody] IEnumerable<InstructorAvailabilityDto> payload)
        {
            if (!_currentUser.InstructorId.HasValue)
            {
                return BadRequest(new { message = "Mevcut kullanıcı bir öğretim elemanı profiline bağlı değil." });
            }

            var slots = payload.Select(p => new InstructorAvailability
            {
                InstructorId = _currentUser.InstructorId.Value,
                TimeSlotId = p.TimeSlotId,
                SemesterId = p.SemesterId,
                Status = p.Status
            });

            await _instructorService.SetAvailabilityAsync(_currentUser.InstructorId.Value, slots);
            return NoContent();
        }
    }
}
