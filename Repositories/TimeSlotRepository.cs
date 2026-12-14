using Microsoft.EntityFrameworkCore;
using Entities;
using Repositories.Data;

namespace Repositories
{
    public class TimeSlotRepository : GenericRepository<TimeSlot>, ITimeSlotRepository
    {
        public TimeSlotRepository(AppDbContext context) : base(context) { }

        public async Task<IEnumerable<TimeSlot>> GetOrderedAsync()
        {
            return await _dbSet
                .OrderBy(t => t.DayOfWeek)
                .ThenBy(t => t.SlotOrder)
                .ToListAsync();
        }

        public async Task<bool> OverlapsAsync(DayOfWeek day, TimeSpan start, TimeSpan end, int? excludeId = null)
        {
            return await _dbSet.AnyAsync(t =>
                t.DayOfWeek == day &&
                (excludeId == null || t.Id != excludeId) &&
                t.StartTime < end && start < t.EndTime);
        }
    }
}
