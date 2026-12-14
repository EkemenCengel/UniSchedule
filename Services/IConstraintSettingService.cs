using Entities;

namespace Services
{
    public interface IConstraintSettingService
    {
        Task<ConstraintSetting?> GetBySemesterIdAsync(int semesterId);
        Task<ConstraintSetting> UpsertAsync(ConstraintSetting setting);
    }
}
