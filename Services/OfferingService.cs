using Entities;
using Repositories;

namespace Services
{
    public class OfferingService : IOfferingService
    {
        private readonly IOfferingRepository _repository;

        public OfferingService(IOfferingRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<Offering>> GetAllAsync()
        {
            return await _repository.GetAllDetailedAsync();
        }

        public async Task<Offering?> GetByIdAsync(int id)
        {
            return await _repository.GetDetailAsync(id);
        }

        public async Task<Offering> CreateAsync(Offering offering)
        {
            return await _repository.AddAsync(offering);
        }

        public async Task<Offering> UpdateAsync(int id, Offering offering)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException($"Offering with id {id} not found.");

            existing.CourseId = offering.CourseId;
            existing.InstructorId = offering.InstructorId;
            existing.StudentGroupId = offering.StudentGroupId;
            existing.SemesterId = offering.SemesterId;
            existing.WeeklySessionCount = offering.WeeklySessionCount;
            existing.SessionDurationSlots = offering.SessionDurationSlots;
            existing.RequiredRoomType = offering.RequiredRoomType;
            existing.MustBeConsecutive = offering.MustBeConsecutive;

            return await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            var exists = await _repository.ExistsAsync(id);
            if (!exists)
                throw new KeyNotFoundException($"Offering with id {id} not found.");

            await _repository.DeleteAsync(id);
        }
    }
}
