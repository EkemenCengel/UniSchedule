using Microsoft.EntityFrameworkCore;
using Entities;
using Repositories.Data;

namespace Repositories
{
    public class StudentGroupRepository : GenericRepository<StudentGroup>, IStudentGroupRepository
    {
        public StudentGroupRepository(AppDbContext context) : base(context) { }

        public async Task<IEnumerable<StudentGroup>> GetAllWithDepartmentAsync()
        {
            return await _dbSet
                .Include(g => g.Department)
                .OrderBy(g => g.Code)
                .ToListAsync();
        }

        public async Task<StudentGroup?> GetDetailAsync(int id)
        {
            return await _dbSet
                .Include(g => g.Department)
                .FirstOrDefaultAsync(g => g.Id == id);
        }
    }
}
