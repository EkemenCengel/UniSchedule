using API.DTOs;
using API.Security;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Repositories.Data;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class OfferingsController : ControllerBase
    {
        private readonly IOfferingService _service;
        private readonly ICurrentUserContext _currentUser;
        private readonly AppDbContext _context;
        private readonly IActivityLogService _audit;

        public OfferingsController(IOfferingService service, ICurrentUserContext currentUser, AppDbContext context, IActivityLogService audit)
        {
            _service = service;
            _currentUser = currentUser;
            _context = context;
            _audit = audit;
        }

        [HttpGet]
        // Model B: Asistan, sınav oluştururken açılan ders listesini okumak zorundadır.
        [Authorize(Policy = "ManageExamData")]
        public async Task<ActionResult<IEnumerable<OfferingDto>>> GetAll()
        {
            var items = await _service.GetAllAsync();
            if (!_currentUser.IsCrossDepartmentScope() && _currentUser.DepartmentId.HasValue)
            {
                items = items.Where(x => x.Course.DepartmentId == _currentUser.DepartmentId.Value);
            }
            return Ok(items.Select(x => x.ToDto()));
        }

        // Cross-dept scope helper'ları (ExamsController pattern'iyle hizalı).
        // GetById/Update/Delete: 404 (info-leak protection — Forbid'den daha güvenli)
        // POST: 403 (kullanıcı bilerek başka bölüme yazıyor)
        private bool ShouldScopeToDepartment() =>
            !_currentUser.IsCrossDepartmentScope() && _currentUser.DepartmentId.HasValue;

        [HttpGet("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<OfferingDto>> GetById(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new { message = "Açılan ders bulunamadı." });
            }
            if (ShouldScopeToDepartment() && item.Course.DepartmentId != _currentUser.DepartmentId)
            {
                // Info-leak protection: 403 yerine 404 (var olduğunu söyleme)
                return NotFound(new { message = "Açılan ders bulunamadı." });
            }
            return Ok(item.ToDto());
        }

        [HttpPost]
        [Authorize(Policy = "ManageAcademicData")]
        [AuditLog("Offering", "create")]
        public async Task<ActionResult<OfferingDto>> Create([FromBody] OfferingCreateDto dto)
        {
            if (ShouldScopeToDepartment())
            {
                var course = await _context.Courses.FindAsync(dto.CourseId);
                if (course == null)
                    return NotFound(new { message = "Ders bulunamadı." });
                if (course.DepartmentId != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Offering", "create", null, course.DepartmentId);
                    return Forbid();
                }
            }

            var entity = new Offering();
            entity.UpdateFromDto(dto);
            var created = await _service.CreateAsync(entity);
            var detail = await _service.GetByIdAsync(created.Id) ?? created;
            return CreatedAtAction(nameof(GetById), new { id = detail.Id }, detail.ToDto());
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        [AuditLog("Offering", "update")]
        public async Task<ActionResult<OfferingDto>> Update(int id, [FromBody] OfferingCreateDto dto)
        {
            // BUG: Önceden update ÇAĞRILDIKTAN SONRA scope kontrolü yapılıyordu — başka bölümün
            // offering'i değiştirilebilir, sonra Forbid dönüyordu. Şimdi update'ten ÖNCE kontrol.
            if (ShouldScopeToDepartment())
            {
                var existing = await _service.GetByIdAsync(id);
                if (existing == null)
                    return NotFound(new { message = "Açılan ders bulunamadı." });
                if (existing.Course.DepartmentId != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Offering", "update", id, existing.Course.DepartmentId);
                    return NotFound(new { message = "Açılan ders bulunamadı." });
                }

                // Yeni offering hedef bölüm ise course'u da kontrol et
                var course = await _context.Courses.FindAsync(dto.CourseId);
                if (course != null && course.DepartmentId != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Offering", "update", id, course.DepartmentId);
                    return Forbid();
                }
            }

            var entity = new Offering();
            entity.UpdateFromDto(dto);
            var updated = await _service.UpdateAsync(id, entity);
            var detail = await _service.GetByIdAsync(updated.Id) ?? updated;
            return Ok(detail.ToDto());
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        [AuditLog("Offering", "delete", "Warning")]
        public async Task<ActionResult> Delete(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new { message = "Açılan ders bulunamadı." });
            }
            if (ShouldScopeToDepartment() && item.Course.DepartmentId != _currentUser.DepartmentId)
            {
                await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Offering", "delete", id, item.Course.DepartmentId);
                return NotFound(new { message = "Açılan ders bulunamadı." });
            }

            await _service.DeleteAsync(id);
            return NoContent();
        }
    }
}
