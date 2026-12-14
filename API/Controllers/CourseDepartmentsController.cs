using API.DTOs;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/course-departments")]
    [Route("api/[controller]")]
    [Authorize]
    public class CourseDepartmentsController : ControllerBase
    {
        private readonly ICourseDepartmentService _service;

        public CourseDepartmentsController(ICourseDepartmentService service)
        {
            _service = service;
        }

        [HttpGet]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<IEnumerable<CourseDepartmentDto>>> GetAll([FromQuery] int? courseId)
        {
            var items = courseId.HasValue
                ? await _service.GetByCourseAsync(courseId.Value)
                : await _service.GetAllAsync();
            return Ok(items.Select(x => x.ToDto()));
        }

        [HttpPost]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<CourseDepartmentDto>> Create([FromBody] CourseDepartmentCreateDto dto)
        {
            var entity = new CourseDepartment
            {
                CourseId = dto.CourseId,
                DepartmentId = dto.DepartmentId,
            };
            var created = await _service.CreateAsync(entity);
            var full = await _service.GetByCourseAsync(created.CourseId);
            var result = full.FirstOrDefault(x => x.Id == created.Id) ?? created;
            return CreatedAtAction(nameof(GetAll), result.ToDto());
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
