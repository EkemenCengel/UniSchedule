using Entities;
using Microsoft.EntityFrameworkCore;
using Repositories;
using Repositories.Data;

namespace Services
{
    public class TimeSlotService : ITimeSlotService
    {
        private readonly ITimeSlotRepository _repository;
        private readonly AppDbContext _context;

        public TimeSlotService(ITimeSlotRepository repository, AppDbContext context)
        {
            _repository = repository;
            _context = context;
        }

        // UI'dan eklenen zaman dilimi bir döneme bağlı gelmez (TermId=null kalır).
        // Aktif akademik döneme bağla ki çizelge/dönem mantığı doğru çalışsın.
        private async Task EnsureTermAsync(TimeSlot slot)
        {
            if (slot.TermId.HasValue && slot.TermId.Value > 0) return;
            slot.TermId = await _context.AcademicTerms
                .Where(t => t.IsActive)
                .Select(t => (int?)t.Id)
                .FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<TimeSlot>> GetAllAsync()
        {
            return await _repository.GetOrderedAsync();
        }

        public async Task<TimeSlot?> GetByIdAsync(int id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<TimeSlot> CreateAsync(TimeSlot slot)
        {
            await EnsureTermAsync(slot);
            await EnsureNoOverlap(slot, null);
            return await _repository.AddAsync(slot);
        }

        public async Task<TimeSlot> UpdateAsync(int id, TimeSlot slot)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException($"TimeSlot with id {id} not found.");

            await EnsureNoOverlap(slot, id);

            existing.DayOfWeek = slot.DayOfWeek;
            existing.StartTime = slot.StartTime;
            existing.EndTime = slot.EndTime;
            existing.SlotOrder = slot.SlotOrder;

            return await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            var exists = await _repository.ExistsAsync(id);
            if (!exists)
                throw new KeyNotFoundException($"TimeSlot with id {id} not found.");

            await _repository.DeleteAsync(id);
        }

        public async Task<IEnumerable<TimeSlot>> BulkCreateAsync(IEnumerable<TimeSlot> slots)
        {
            var created = new List<TimeSlot>();
            foreach (var slot in slots)
            {
                await EnsureTermAsync(slot);
                await EnsureNoOverlap(slot, null);
                created.Add(await _repository.AddAsync(slot));
            }
            return created;
        }

        private async Task EnsureNoOverlap(TimeSlot slot, int? excludeId)
        {
            var overlaps = await _repository.OverlapsAsync(slot.DayOfWeek, slot.StartTime, slot.EndTime, excludeId);
            if (overlaps)
                throw new InvalidOperationException("Aynı gün ve zaman aralığında çakışan bir zaman dilimi mevcut.");
        }
    }
}
