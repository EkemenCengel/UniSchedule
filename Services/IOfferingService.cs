using Entities;

namespace Services
{
    public interface IOfferingService
    {
        Task<IEnumerable<Offering>> GetAllAsync();
        Task<Offering?> GetByIdAsync(int id);
        Task<Offering> CreateAsync(Offering offering);
        Task<Offering> UpdateAsync(int id, Offering offering);
        Task DeleteAsync(int id);
    }
}
