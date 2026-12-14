using Entities;

namespace Repositories
{
    public interface IConstraintSettingRepository : IGenericRepository<ConstraintSetting>
    {
        Task<ConstraintSetting?> GetBySemesterIdAsync(int semesterId);
    }
}
