using Entities;

namespace Services
{
    public interface IConstraintInstanceService
    {
        Task<IEnumerable<ConstraintInstance>> GetAllAsync();
        Task<IEnumerable<ConstraintInstance>> GetByTermAsync(int termId);
        Task<ConstraintInstance?> GetByIdAsync(int id);
        Task<ConstraintInstance> CreateAsync(ConstraintInstance instance);
        Task<ConstraintInstance> CreateWithParametersAsync(ConstraintInstance instance, IEnumerable<ConstraintParam> parameters);
        Task<ConstraintInstance> UpdateAsync(int id, ConstraintInstance instance);
        Task ToggleActiveAsync(int id);
        Task DeleteAsync(int id);
    }
}
