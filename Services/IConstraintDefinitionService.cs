using Entities;

namespace Services
{
    public interface IConstraintDefinitionService
    {
        Task<IEnumerable<ConstraintDefinition>> GetAllAsync();
        Task<ConstraintDefinition?> GetByIdAsync(int id);
        Task<ConstraintDefinition?> GetByCodeAsync(string code);
        Task<ConstraintDefinition> CreateAsync(ConstraintDefinition definition);
        Task<ConstraintDefinition> UpdateAsync(int id, ConstraintDefinition definition);
        Task DeleteAsync(int id);
    }
}
