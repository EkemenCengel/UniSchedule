using API.DTOs;
using API.Security;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CoursesController : ControllerBase
    {
        private readonly ICourseService _service;
        private readonly ICurrentUserContext _currentUser;
        private readonly IActivityLogService _audit;

        public CoursesController(ICourseService service, ICurrentUserContext currentUser, IActivityLogService audit)
        {
            _service = service;
            _currentUser = currentUser;
            _audit = audit;
        }

        [HttpGet]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<IEnumerable<CourseDto>>> GetAll()
        {
            var items = await _service.GetAllAsync();
            if (!_currentUser.IsCrossDepartmentScope() && _currentUser.DepartmentId.HasValue)
            {
                items = items.Where(x => x.DepartmentId == _currentUser.DepartmentId.Value);
            }
            return Ok(items.Select(x => x.ToDto()));
        }

        // Cross-dept scope helper
        private bool ShouldScopeToDepartment() =>
            !_currentUser.IsCrossDepartmentScope() && _currentUser.DepartmentId.HasValue;

        [HttpGet("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<CourseDto>> GetById(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new { message = "Ders bulunamadı." });
            }
            if (ShouldScopeToDepartment() && item.DepartmentId != _currentUser.DepartmentId)
            {
                return NotFound(new { message = "Ders bulunamadı." });
            }
            return Ok(item.ToDto());
        }

        [HttpPost]
        [Authorize(Policy = "ManageAcademicData")]
        [AuditLog("Course", "create")]
        public async Task<ActionResult<CourseDto>> Create([FromBody] CourseCreateDto dto)
        {
            if (ShouldScopeToDepartment() && dto.DepartmentId != _currentUser.DepartmentId)
            {
                await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Course", "create", null, dto.DepartmentId);
                return Forbid();
            }

            var entity = new Course();
            entity.UpdateFromDto(dto);
            var created = await _service.CreateAsync(entity);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created.ToDto());
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        [AuditLog("Course", "update")]
        public async Task<ActionResult<CourseDto>> Update(int id, [FromBody] CourseCreateDto dto)
        {
            // BUG fix: önceden mevcut entity'in DepartmentId'i kontrol edilmiyordu —
            // başka bölümün dersini kendi bölümüne taşımak mümkündü.
            if (ShouldScopeToDepartment())
            {
                var existing = await _service.GetByIdAsync(id);
                if (existing == null)
                    return NotFound(new { message = "Ders bulunamadı." });
                if (existing.DepartmentId != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Course", "update", id, existing.DepartmentId);
                    return NotFound(new { message = "Ders bulunamadı." });
                }
                if (dto.DepartmentId != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Course", "update", id, dto.DepartmentId);
                    return Forbid();
                }
            }

            var entity = new Course();
            entity.UpdateFromDto(dto);
            var updated = await _service.UpdateAsync(id, entity);
            return Ok(updated.ToDto());
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        [AuditLog("Course", "delete", "Warning")]
        public async Task<ActionResult> Delete(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new { message = "Ders bulunamadı." });
            }
            if (ShouldScopeToDepartment() && item.DepartmentId != _currentUser.DepartmentId)
            {
                await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Course", "delete", id, item.DepartmentId);
                return NotFound(new { message = "Ders bulunamadı." });
            }

            await _service.DeleteAsync(id);
            return NoContent();
        }
    }
}
