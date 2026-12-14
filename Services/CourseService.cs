using Entities;
using Repositories;

namespace Services
{
    public class CourseService : ICourseService
    {
        private readonly ICourseRepository _repository;

        public CourseService(ICourseRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<Course>> GetAllAsync()
        {
            return await _repository.GetAllWithDepartmentAsync();
        }

        public async Task<Course?> GetByIdAsync(int id)
        {
            return await _repository.GetDetailAsync(id);
        }

        public async Task<Course> CreateAsync(Course course)
        {
            // Soft-delete pattern: DB-level unique index (CurriculumId, Code).
            return await _repository.AddOrRestoreAsync(
                course,
                x => x.CurriculumId == course.CurriculumId && x.Code == course.Code);
        }

        public async Task<Course> UpdateAsync(int id, Course course)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException($"Course with id {id} not found.");

            existing.Code = course.Code;
            existing.Name = course.Name;
            existing.HoursTheory = course.HoursTheory;
            existing.HoursLab = course.HoursLab;
            existing.RequiresLab = course.RequiresLab;
            existing.DepartmentId = course.DepartmentId;

            return await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            var exists = await _repository.ExistsAsync(id);
            if (!exists)
                throw new KeyNotFoundException($"Course with id {id} not found.");

            await _repository.DeleteAsync(id);
        }
    }
}
