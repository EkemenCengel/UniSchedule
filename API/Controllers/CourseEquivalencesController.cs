using API.DTOs;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/course-equivalences")]
    [Route("api/[controller]")]
    [Authorize]
    public class CourseEquivalencesController : ControllerBase
    {
        private readonly ICourseEquivalenceService _service;

        public CourseEquivalencesController(ICourseEquivalenceService service)
        {
            _service = service;
        }

        [HttpGet]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<IEnumerable<CourseEquivalenceDto>>> GetAll([FromQuery] int? courseId)
        {
            var items = courseId.HasValue
                ? await _service.GetByCourseAsync(courseId.Value)
                : await _service.GetAllAsync();
            return Ok(items.Select(x => x.ToDto()));
        }

        [HttpPost]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<CourseEquivalenceDto>> Create([FromBody] CourseEquivalenceCreateDto dto)
        {
            var entity = new CourseEquivalence
            {
                CourseId1 = dto.CourseId1,
                CourseId2 = dto.CourseId2,
                EquivalenceType = dto.EquivalenceType,
            };
            var created = await _service.CreateAsync(entity);
            var full = await _service.GetByCourseAsync(created.CourseId1);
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
