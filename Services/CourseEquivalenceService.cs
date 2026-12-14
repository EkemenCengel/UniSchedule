using Entities;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Services
{
    public class CourseEquivalenceService : ICourseEquivalenceService
    {
        private readonly IGenericRepository<CourseEquivalence> _repository;

        public CourseEquivalenceService(IGenericRepository<CourseEquivalence> repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<CourseEquivalence>> GetAllAsync()
        {
            return await _repository.Query()
                .Include(ce => ce.Course1)
                .Include(ce => ce.Course2)
                .OrderBy(ce => ce.Course1.Code)
                .ToListAsync();
        }

        public async Task<IEnumerable<CourseEquivalence>> GetByCourseAsync(int courseId)
        {
            return await _repository.Query()
                .Include(ce => ce.Course1)
                .Include(ce => ce.Course2)
                .Where(ce => ce.CourseId1 == courseId || ce.CourseId2 == courseId)
                .ToListAsync();
        }

        public async Task<CourseEquivalence> CreateAsync(CourseEquivalence entity)
        {
            return await _repository.AddAsync(entity);
        }

        public async Task DeleteAsync(int id)
        {
            if (!await _repository.ExistsAsync(id))
                throw new KeyNotFoundException($"CourseEquivalence with id {id} not found.");

            await _repository.DeleteAsync(id);
        }
    }
}
