using Entities;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Services
{
    public class CourseDepartmentService : ICourseDepartmentService
    {
        private readonly IGenericRepository<CourseDepartment> _repository;

        public CourseDepartmentService(IGenericRepository<CourseDepartment> repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<CourseDepartment>> GetAllAsync()
        {
            return await _repository.Query()
                .Include(cd => cd.Course)
                .Include(cd => cd.Department)
                .OrderBy(cd => cd.Course.Code)
                .ToListAsync();
        }

        public async Task<IEnumerable<CourseDepartment>> GetByCourseAsync(int courseId)
        {
            return await _repository.Query()
                .Include(cd => cd.Course)
                .Include(cd => cd.Department)
                .Where(cd => cd.CourseId == courseId)
                .ToListAsync();
        }

        public async Task<CourseDepartment> CreateAsync(CourseDepartment entity)
        {
            return await _repository.AddAsync(entity);
        }

        public async Task DeleteAsync(int id)
        {
            if (!await _repository.ExistsAsync(id))
                throw new KeyNotFoundException($"CourseDepartment with id {id} not found.");

            await _repository.DeleteAsync(id);
        }
    }
}
