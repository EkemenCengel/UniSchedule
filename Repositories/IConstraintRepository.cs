using Entities;

namespace Repositories
{
    public interface IConstraintRepository : IGenericRepository<Constraint>
    {
        Task<IEnumerable<Constraint>> GetActiveAsync();
    }
}
