using Microsoft.EntityFrameworkCore;
using Entities;
using Repositories.Data;

namespace Repositories
{
    public class OfferingRepository : GenericRepository<Offering>, IOfferingRepository
    {
        public OfferingRepository(AppDbContext context) : base(context) { }

        public async Task<IEnumerable<Offering>> GetAllDetailedAsync()
        {
            return await _dbSet
                .Include(o => o.Course)
                .Include(o => o.Instructor)
                .Include(o => o.StudentGroup)
                .Include(o => o.Semester)
                .OrderBy(o => o.Course.Code)
                .ToListAsync();
        }

        public async Task<Offering?> GetDetailAsync(int id)
        {
            return await _dbSet
                .Include(o => o.Course)
                .Include(o => o.Instructor)
                .Include(o => o.StudentGroup)
                .Include(o => o.Semester)
                .FirstOrDefaultAsync(o => o.Id == id);
        }
    }
}
