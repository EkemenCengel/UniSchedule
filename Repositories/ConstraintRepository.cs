using Microsoft.EntityFrameworkCore;
using Entities;
using Repositories.Data;

namespace Repositories
{
    public class ConstraintRepository : GenericRepository<Constraint>, IConstraintRepository
    {
        public ConstraintRepository(AppDbContext context) : base(context) { }

        public async Task<IEnumerable<Constraint>> GetActiveAsync()
        {
            return await _dbSet
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();
        }
    }
}
