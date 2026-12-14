using Entities;

namespace Services
{
    public interface IScheduleScenarioService
    {
        Task<IEnumerable<ScheduleScenario>> GetAllAsync();
        Task<IEnumerable<ScheduleScenario>> GetByTermAsync(int termId);
        Task<ScheduleScenario?> GetByIdAsync(int id);
        Task<ScheduleScenario> CreateAsync(ScheduleScenario scenario);
        Task<ScheduleScenario> UpdateAsync(int id, ScheduleScenario scenario);
        Task<ScheduleScenario> ApproveAsync(int id, string userId);
        Task<ScheduleScenario> RejectAsync(int id, string userId);
        Task DeleteAsync(int id);
    }
}
