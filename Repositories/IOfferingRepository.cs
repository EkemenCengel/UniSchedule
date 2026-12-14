using Entities;

namespace Repositories
{
    public interface IOfferingRepository : IGenericRepository<Offering>
    {
        Task<IEnumerable<Offering>> GetAllDetailedAsync();
        Task<Offering?> GetDetailAsync(int id);
    }
}
