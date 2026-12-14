using API.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Services;

namespace API.Security
{
    /// <summary>
    /// Controller action'larına eklendiğinde, action başarıyla tamamlanırsa (status &lt; 400)
    /// otomatik olarak audit log entry'si üretir.
    /// </summary>
    /// <example>
    /// [AuditLog("Department", AuditAction.Create)]
    /// [HttpPost]
    /// public async Task&lt;ActionResult&gt; Create(...)
    /// </example>
    [AttributeUsage(AttributeTargets.Method)]
    public class AuditLogAttribute : Attribute, IAsyncActionFilter
    {
        public string EntityType { get; }
        public string Action { get; }
        public string Severity { get; }

        public AuditLogAttribute(string entityType, string action, string severity = "Info")
        {
            EntityType = entityType;
            Action = action;
            Severity = severity;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            // Route'daki id parametresini message'a katmak için yakala
            var idParam = context.ActionArguments.TryGetValue("id", out var idVal) ? idVal?.ToString() : null;

            var executed = await next();

            // Sadece başarılı action'lar loglanır. Exception veya 4xx/5xx response loglanmaz.
            if (executed.Exception != null) return;
            // BUG fix (Sweep #13 live test): ForbidResult/ChallengeResult IStatusCodeActionResult
            // implement etmiyor — default 200 olarak görülüyordu, cross-dept blocked Forbid()
            // yine de "başarılı" log atıyordu. Aşağıdaki açık check'lerle önlüyoruz.
            var statusCode = executed.Result switch
            {
                ForbidResult => 403,
                ChallengeResult => 401,
                IStatusCodeActionResult sc => sc.StatusCode ?? 200,
                _ => 200,
            };
            if (statusCode >= 400) return;
            // Response zaten yazıldıysa (middleware, exception handler) ekstra güvenlik
            if (context.HttpContext.Response.StatusCode >= 400) return;

            var audit = context.HttpContext.RequestServices.GetService(typeof(IActivityLogService)) as IActivityLogService;
            var currentUser = context.HttpContext.RequestServices.GetService(typeof(ICurrentUserContext)) as ICurrentUserContext;
            if (audit == null) return;

            // IP — X-Forwarded-For varsa oradan, yoksa RemoteIp
            var forwarded = context.HttpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            var ip = !string.IsNullOrWhiteSpace(forwarded)
                ? forwarded.Split(',')[0].Trim()
                : context.HttpContext.Connection.RemoteIpAddress?.ToString();

            var msg = idParam != null
                ? $"{Action.ToUpperInvariant()} {EntityType} #{idParam}"
                : $"{Action.ToUpperInvariant()} {EntityType}";

            await audit.LogAsync(new ActivityLogEntry
            {
                ActivityType = $"{EntityType.ToLowerInvariant()}-{Action.ToLowerInvariant()}",
                EntityType = EntityType,
                Message = msg,
                UserId = currentUser?.UserId,
                Username = currentUser?.Username,
                DepartmentId = currentUser?.DepartmentId,
                Severity = Severity,
                IpAddress = ip,
                Success = true,
            });
        }
    }
}
