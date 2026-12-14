using Entities;

namespace Repositories
{
    public interface IRoomRepository : IGenericRepository<Room>
    {
        Task<IEnumerable<Room>> GetAllOrderedAsync();
    }
}
