using Microsoft.EntityFrameworkCore;
using Entities;
using Repositories.Data;

namespace Repositories
{
    public class ConstraintSettingRepository : GenericRepository<ConstraintSetting>, IConstraintSettingRepository
    {
        public ConstraintSettingRepository(AppDbContext context) : base(context) { }

        public async Task<ConstraintSetting?> GetBySemesterIdAsync(int semesterId)
        {
            return await _dbSet.FirstOrDefaultAsync(cs => cs.SemesterId == semesterId);
        }
    }
}
