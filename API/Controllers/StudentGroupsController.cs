using API.DTOs;
using API.Security;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/student-groups")]
    [Route("api/[controller]")]
    [Authorize]
    public class StudentGroupsController : ControllerBase
    {
        private readonly IStudentGroupService _service;
        private readonly ICurrentUserContext _currentUser;
        private readonly IActivityLogService _audit;

        public StudentGroupsController(IStudentGroupService service, ICurrentUserContext currentUser, IActivityLogService audit)
        {
            _service = service;
            _currentUser = currentUser;
            _audit = audit;
        }

        [HttpGet]
        // Model B: Asistan, sınav programını öğrenci grupları bazında görüntülemek için listeye okuma erişimi ister.
        [Authorize(Policy = "ManageExamData")]
        public async Task<ActionResult<IEnumerable<StudentGroupDto>>> GetAll()
        {
            var items = await _service.GetAllAsync();
            if (!_currentUser.IsCrossDepartmentScope() && _currentUser.DepartmentId.HasValue)
            {
                items = items.Where(x => x.DepartmentId == _currentUser.DepartmentId.Value);
            }
            return Ok(items.Select(x => x.ToDto()));
        }

        // Cross-dept scope helper (ExamsController pattern'iyle hizalı).
        private bool ShouldScopeToDepartment() =>
            !_currentUser.IsCrossDepartmentScope() && _currentUser.DepartmentId.HasValue;

        [HttpGet("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<StudentGroupDto>> GetById(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new { message = "Öğrenci grubu bulunamadı." });
            }
            if (ShouldScopeToDepartment() && item.DepartmentId != _currentUser.DepartmentId)
            {
                return NotFound(new { message = "Öğrenci grubu bulunamadı." });
            }
            return Ok(item.ToDto());
        }

        [HttpPost]
        [Authorize(Policy = "ManageAcademicData")]
        [AuditLog("StudentGroup", "create")]
        public async Task<ActionResult<StudentGroupDto>> Create([FromBody] StudentGroupCreateDto dto)
        {
            if (ShouldScopeToDepartment() && dto.DepartmentId != _currentUser.DepartmentId)
            {
                await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "StudentGroup", "create", null, dto.DepartmentId);
                return Forbid();
            }

            var entity = new StudentGroup();
            entity.UpdateFromDto(dto);
            var created = await _service.CreateAsync(entity);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created.ToDto());
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        [AuditLog("StudentGroup", "update")]
        public async Task<ActionResult<StudentGroupDto>> Update(int id, [FromBody] StudentGroupCreateDto dto)
        {
            // BUG fix: önceden sadece dto.DepartmentId kontrol ediliyordu — başka bölümün
            // grubunu kendi bölümüne taşımak mümkündü. Şimdi mevcut entity de kontrol ediliyor.
            if (ShouldScopeToDepartment())
            {
                var existing = await _service.GetByIdAsync(id);
                if (existing == null)
                    return NotFound(new { message = "Öğrenci grubu bulunamadı." });
                if (existing.DepartmentId != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "StudentGroup", "update", id, existing.DepartmentId);
                    return NotFound(new { message = "Öğrenci grubu bulunamadı." });
                }
                if (dto.DepartmentId != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "StudentGroup", "update", id, dto.DepartmentId);
                    return Forbid();
                }
            }

            var entity = new StudentGroup();
            entity.UpdateFromDto(dto);
            var updated = await _service.UpdateAsync(id, entity);
            return Ok(updated.ToDto());
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        [AuditLog("StudentGroup", "delete", "Warning")]
        public async Task<ActionResult> Delete(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new { message = "Öğrenci grubu bulunamadı." });
            }
            if (ShouldScopeToDepartment() && item.DepartmentId != _currentUser.DepartmentId)
            {
                await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "StudentGroup", "delete", id, item.DepartmentId);
                return NotFound(new { message = "Öğrenci grubu bulunamadı." });
            }

            await _service.DeleteAsync(id);
            return NoContent();
        }
    }
}
