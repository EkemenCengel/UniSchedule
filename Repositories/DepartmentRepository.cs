using Microsoft.EntityFrameworkCore;
using Entities;
using Repositories.Data;

namespace Repositories
{
    public class DepartmentRepository : GenericRepository<Department>, IDepartmentRepository
    {
        public DepartmentRepository(AppDbContext context) : base(context) { }

        public async Task<IEnumerable<Department>> GetAllWithRelationsAsync()
        {
            return await _dbSet
                .Include(d => d.FacultyEntity)
                .Include(d => d.Courses)
                .Include(d => d.Instructors)
                .Include(d => d.StudentGroups)
                .OrderBy(d => d.Name)
                .ToListAsync();
        }

        public async Task<Department?> GetDetailAsync(int id)
        {
            return await _dbSet
                .Include(d => d.FacultyEntity)
                .Include(d => d.Courses)
                .Include(d => d.Instructors)
                .Include(d => d.StudentGroups)
                .FirstOrDefaultAsync(d => d.Id == id);
        }
    }
}
