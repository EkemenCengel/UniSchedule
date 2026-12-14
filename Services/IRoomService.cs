using Entities;

namespace Services
{
    public interface IRoomService
    {
        Task<IEnumerable<Room>> GetAllAsync();
        Task<Room?> GetByIdAsync(int id);
        Task<Room> CreateAsync(Room room);
        Task<Room> UpdateAsync(int id, Room room);
        Task DeleteAsync(int id);
    }
}
