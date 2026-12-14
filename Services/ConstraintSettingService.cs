using Entities;
using Repositories;

namespace Services
{
    public class ConstraintSettingService : IConstraintSettingService
    {
        private readonly IConstraintSettingRepository _repository;

        public ConstraintSettingService(IConstraintSettingRepository repository)
        {
            _repository = repository;
        }

        public async Task<ConstraintSetting?> GetBySemesterIdAsync(int semesterId)
        {
            return await _repository.GetBySemesterIdAsync(semesterId);
        }

        public async Task<ConstraintSetting> UpsertAsync(ConstraintSetting setting)
        {
            var existing = await _repository.GetBySemesterIdAsync(setting.SemesterId);
            if (existing == null)
                return await _repository.AddAsync(setting);

            existing.MaxDailyHours = setting.MaxDailyHours;
            existing.LunchBreakStart = setting.LunchBreakStart;
            existing.LunchBreakEnd = setting.LunchBreakEnd;
            existing.AvailabilityStart = setting.AvailabilityStart;
            existing.AvailabilityEnd = setting.AvailabilityEnd;
            existing.DefaultSolveTimeout = setting.DefaultSolveTimeout;

            return await _repository.UpdateAsync(existing);
        }
    }
}
