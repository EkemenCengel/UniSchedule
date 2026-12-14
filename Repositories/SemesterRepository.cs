using Microsoft.EntityFrameworkCore;
using Entities;
using Entities.Enums;
using Repositories.Data;

namespace Repositories
{
    public class SemesterRepository : GenericRepository<Semester>, ISemesterRepository
    {
        public SemesterRepository(AppDbContext context) : base(context) { }

        public async Task<IEnumerable<Semester>> GetAllOrderedAsync()
        {
            return await _dbSet
                .OrderByDescending(s => s.Year)
                .ThenByDescending(s => s.Period)
                .ToListAsync();
        }

        public async Task<Semester?> GetActiveAsync()
        {
            return await _dbSet.FirstOrDefaultAsync(s => s.IsActive);
        }
    }
}
