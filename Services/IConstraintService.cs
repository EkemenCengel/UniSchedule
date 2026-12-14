using Entities;

namespace Services
{
    public interface IConstraintService
    {
        Task<IEnumerable<Constraint>> GetAllAsync();
        Task<Constraint?> GetByIdAsync(int id);
        Task<Constraint> CreateAsync(Constraint constraint);
        Task<Constraint> UpdateAsync(int id, Constraint constraint);
        Task DeleteAsync(int id);
    }
}
