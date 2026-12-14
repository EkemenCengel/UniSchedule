using Entities;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Services
{
    public class NotificationService : INotificationService
    {
        private readonly IGenericRepository<Notification> _repository;

        public NotificationService(IGenericRepository<Notification> repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<Notification>> GetForUserAsync(string userId)
        {
            return await _repository.Query()
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<Notification>> GetUnreadForUserAsync(string userId)
        {
            return await _repository.Query()
                .Where(n => n.UserId == userId && !n.IsRead)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();
        }

        public async Task<Notification?> GetByIdAsync(int id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<Notification> CreateAsync(Notification notification)
        {
            return await _repository.AddAsync(notification);
        }

        public async Task MarkReadAsync(int id, string userId)
        {
            var notification = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"#{id} numaralı bildirim bulunamadı.");

            if (notification.UserId != userId)
                throw new UnauthorizedAccessException("Başka bir kullanıcının bildirimini işaretleyemezsiniz.");

            notification.IsRead = true;
            await _repository.UpdateAsync(notification);
        }

        public async Task MarkAllReadAsync(string userId)
        {
            var unread = await _repository.Query()
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync();

            foreach (var n in unread)
            {
                n.IsRead = true;
                await _repository.UpdateAsync(n);
            }
        }

        public async Task DeleteAsync(int id, string userId)
        {
            var notification = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"#{id} numaralı bildirim bulunamadı.");

            if (notification.UserId != userId)
                throw new UnauthorizedAccessException("Başka bir kullanıcının bildirimini silemezsiniz.");

            await _repository.DeleteAsync(id);
        }
    }
}
