using Entities;

namespace Services
{
    public interface ITimeSlotService
    {
        Task<IEnumerable<TimeSlot>> GetAllAsync();
        Task<TimeSlot?> GetByIdAsync(int id);
        Task<TimeSlot> CreateAsync(TimeSlot slot);
        Task<TimeSlot> UpdateAsync(int id, TimeSlot slot);
        Task DeleteAsync(int id);
        Task<IEnumerable<TimeSlot>> BulkCreateAsync(IEnumerable<TimeSlot> slots);
    }
}
