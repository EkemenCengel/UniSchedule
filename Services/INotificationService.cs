using Entities;

namespace Services
{
    public interface INotificationService
    {
        Task<IEnumerable<Notification>> GetForUserAsync(string userId);
        Task<IEnumerable<Notification>> GetUnreadForUserAsync(string userId);
        Task<Notification?> GetByIdAsync(int id);
        Task<Notification> CreateAsync(Notification notification);
        Task MarkReadAsync(int id, string userId);
        Task MarkAllReadAsync(string userId);
        Task DeleteAsync(int id, string userId);
    }
}
