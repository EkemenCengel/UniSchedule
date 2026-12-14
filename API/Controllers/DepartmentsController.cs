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
    public class DepartmentsController : ControllerBase
    {
        private readonly IDepartmentService _service;
        private readonly ICurrentUserContext _currentUser;

        public DepartmentsController(IDepartmentService service, ICurrentUserContext currentUser)
        {
            _service = service;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<IEnumerable<DepartmentDto>>> GetAll()
        {
            var items = await _service.GetAllAsync();
            if (!_currentUser.IsCrossDepartmentScope() && _currentUser.DepartmentId.HasValue)
            {
                items = items.Where(x => x.Id == _currentUser.DepartmentId.Value);
            }
            return Ok(items.Select(x => x.ToDto()));
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<DepartmentDto>> GetById(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null)
            {
                return NotFound(new { message = "Bölüm bulunamadı." });
            }
            // Bilgi sızıntısını önlemek için 403 yerine 404 (Courses/Exams ile hizalı).
            if (!_currentUser.IsCrossDepartmentScope() && _currentUser.DepartmentId.HasValue && _currentUser.DepartmentId != id)
            {
                return NotFound(new { message = "Bölüm bulunamadı." });
            }
            return Ok(item.ToDto());
        }

        [HttpPost]
        [Authorize(Policy = "RequireAdmin")]
        [AuditLog("Department", "create")]
        public async Task<ActionResult<DepartmentDto>> Create([FromBody] DepartmentCreateDto dto)
        {
            var entity = new Department();
            entity.UpdateFromDto(dto);
            var created = await _service.CreateAsync(entity);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created.ToDto());
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "RequireAdmin")]
        [AuditLog("Department", "update")]
        public async Task<ActionResult<DepartmentDto>> Update(int id, [FromBody] DepartmentCreateDto dto)
        {
            var entity = new Department();
            entity.UpdateFromDto(dto);
            var updated = await _service.UpdateAsync(id, entity);
            return Ok(updated.ToDto());
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = "RequireAdmin")]
        [AuditLog("Department", "delete", "Warning")]
        public async Task<ActionResult> Delete(int id)
        {
            await _service.DeleteAsync(id);
            return NoContent();
        }
    }
}
