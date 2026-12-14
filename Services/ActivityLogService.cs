using Entities;
using Repositories.Data;

namespace Services
{
    public class ActivityLogService : IActivityLogService
    {
        private readonly AppDbContext _context;

        public ActivityLogService(AppDbContext context)
        {
            _context = context;
        }

        // Geriye dönük basit overload — eski çağrı yerleri (ScheduleService vs.) bozulmasın
        public Task<ActivityLog> LogAsync(string activityType, string entityType, string message, string? userId = null, int? departmentId = null)
        {
            return LogAsync(new ActivityLogEntry
            {
                ActivityType = activityType,
                EntityType = entityType,
                Message = message,
                UserId = userId,
                DepartmentId = departmentId,
            });
        }

        public async Task<ActivityLog> LogAsync(ActivityLogEntry entry)
        {
            var item = new ActivityLog
            {
                ActivityType = entry.ActivityType,
                EntityType = entry.EntityType,
                Message = entry.Message,
                UserId = entry.UserId,
                Username = entry.Username,
                DepartmentId = entry.DepartmentId,
                Severity = entry.Severity,
                IpAddress = entry.IpAddress,
                Success = entry.Success,
            };

            _context.ActivityLogs.Add(item);
            await _context.SaveChangesAsync();
            return item;
        }
    }
}
