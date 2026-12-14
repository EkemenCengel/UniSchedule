using Microsoft.EntityFrameworkCore;
using Entities;
using Repositories.Data;

namespace Repositories
{
    public class CourseRepository : GenericRepository<Course>, ICourseRepository
    {
        public CourseRepository(AppDbContext context) : base(context) { }

        public async Task<IEnumerable<Course>> GetAllWithDepartmentAsync()
        {
            return await _dbSet
                .Include(c => c.Department)
                .OrderBy(c => c.Code)
                .ToListAsync();
        }

        public async Task<Course?> GetDetailAsync(int id)
        {
            return await _dbSet
                .Include(c => c.Department)
                .FirstOrDefaultAsync(c => c.Id == id);
        }
    }
}
