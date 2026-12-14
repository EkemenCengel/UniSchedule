using Entities;

namespace Repositories
{
    public interface ITimeSlotRepository : IGenericRepository<TimeSlot>
    {
        Task<IEnumerable<TimeSlot>> GetOrderedAsync();
        Task<bool> OverlapsAsync(DayOfWeek day, TimeSpan start, TimeSpan end, int? excludeId = null);
    }
}
