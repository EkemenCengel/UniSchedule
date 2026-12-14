using Microsoft.AspNetCore.Mvc;
using Services;

namespace API.Security
{
    /// <summary>
    /// Controller'lardan kolayca audit log atmaya yarayan extension method'lar.
    /// </summary>
    public static class AuditHelpers
    {
        /// <summary>
        /// Cross-department erişim denemesi (Forbid veya 404-info-leak) loglanır.
        /// <para>Saldırı/casusluk denemelerinin izlenmesi için Warning severity.</para>
        /// </summary>
        public static async Task LogCrossDeptAttemptAsync(
            this ControllerBase controller,
            IActivityLogService audit,
            ICurrentUserContext currentUser,
            string entityType,
            string action,
            int? targetId = null,
            int? targetDepartmentId = null)
        {
            var forwarded = controller.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            var ip = !string.IsNullOrWhiteSpace(forwarded)
                ? forwarded.Split(',')[0].Trim()
                : controller.HttpContext.Connection.RemoteIpAddress?.ToString();

            var msg = targetId.HasValue
                ? $"Cross-dept attempt: {action} {entityType} #{targetId} (target dept={targetDepartmentId?.ToString() ?? "?"}, user dept={currentUser.DepartmentId?.ToString() ?? "?"})"
                : $"Cross-dept attempt: {action} {entityType} (target dept={targetDepartmentId?.ToString() ?? "?"}, user dept={currentUser.DepartmentId?.ToString() ?? "?"})";

            await audit.LogAsync(new ActivityLogEntry
            {
                ActivityType = "cross-dept-blocked",
                EntityType = entityType,
                Message = msg,
                UserId = currentUser.UserId,
                Username = currentUser.Username,
                DepartmentId = currentUser.DepartmentId,
                Severity = "Warning",
                IpAddress = ip,
                Success = false,
            });
        }
    }
}
