using Entities;

namespace Services
{
    public interface IActivityLogService
    {
        /// <summary>Geriye dönük uyumlu basit overload. Severity=Info, Success=true.</summary>
        Task<ActivityLog> LogAsync(string activityType, string entityType, string message, string? userId = null, int? departmentId = null);

        /// <summary>Tam-detay overload — security event'ler ve denetim kayıtları için.</summary>
        Task<ActivityLog> LogAsync(ActivityLogEntry entry);
    }

    public class ActivityLogEntry
    {
        public string ActivityType { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? UserId { get; set; }
        public string? Username { get; set; }
        public int? DepartmentId { get; set; }
        public string Severity { get; set; } = "Info";
        public string? IpAddress { get; set; }
        public bool Success { get; set; } = true;
    }
}
