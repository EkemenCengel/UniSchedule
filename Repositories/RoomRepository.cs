using Microsoft.EntityFrameworkCore;
using Entities;
using Repositories.Data;

namespace Repositories
{
    public class RoomRepository : GenericRepository<Room>, IRoomRepository
    {
        public RoomRepository(AppDbContext context) : base(context) { }

        public async Task<IEnumerable<Room>> GetAllOrderedAsync()
        {
            return await _dbSet
                .OrderBy(r => r.Building)
                .ThenBy(r => r.Code)
                .ToListAsync();
        }
    }
}
