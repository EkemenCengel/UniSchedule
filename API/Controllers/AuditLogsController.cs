using System.Globalization;
using System.Text;
using API.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Repositories.Data;

namespace API.Controllers
{
    /// <summary>
    /// Denetim kayıtları (audit log). Sadece SuperAdmin/Root görür.
    /// Filter destek: activityType, severity, success, fromDate, toDate, query (free-text Message/Username).
    /// </summary>
    [ApiController]
    [Route("api/audit-logs")]
    [Route("api/[controller]")]
    [Authorize(Policy = "RequireAdmin")]
    public class AuditLogsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AuditLogsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<AuditLogDto>>> GetAll(
            [FromQuery] string? activityType,
            [FromQuery] string? severity,
            [FromQuery] bool? success,
            [FromQuery] string? username,
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to,
            [FromQuery] string? q,
            [FromQuery] int take = 200)
        {
            // take cap'i 1000 ile sınırla — UI tarafında pagination eklenmeden büyük çekimleri engelle
            take = Math.Clamp(take, 1, 1000);

            var query = _context.ActivityLogs.AsQueryable();
            if (!string.IsNullOrWhiteSpace(activityType))
                query = query.Where(x => x.ActivityType == activityType);
            if (!string.IsNullOrWhiteSpace(severity))
                query = query.Where(x => x.Severity == severity);
            if (success.HasValue)
                query = query.Where(x => x.Success == success.Value);
            if (!string.IsNullOrWhiteSpace(username))
                query = query.Where(x => x.Username != null && x.Username.Contains(username));
            if (from.HasValue)
                query = query.Where(x => x.CreatedAt >= from.Value);
            if (to.HasValue)
                query = query.Where(x => x.CreatedAt <= to.Value);
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(x => x.Message.Contains(q) || (x.Username != null && x.Username.Contains(q)));

            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Take(take)
                .ToListAsync();
            return Ok(items.Select(x => x.ToDto()));
        }

        /// <summary>Distinct activity tipleri (filter dropdown'ı için).</summary>
        [HttpGet("activity-types")]
        public async Task<ActionResult<IEnumerable<string>>> GetActivityTypes()
        {
            var types = await _context.ActivityLogs
                .Select(x => x.ActivityType)
                .Distinct()
                .OrderBy(x => x)
                .ToListAsync();
            return Ok(types);
        }

        /// <summary>
        /// Audit log kayıtlarını CSV olarak indirir. GetAll ile aynı filtreler.
        /// Excel'de düzgün UTF-8 algılansın diye BOM ile başlıyor.
        /// </summary>
        [HttpGet("export")]
        public async Task<IActionResult> ExportCsv(
            [FromQuery] string? activityType,
            [FromQuery] string? severity,
            [FromQuery] bool? success,
            [FromQuery] string? username,
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to,
            [FromQuery] string? q,
            [FromQuery] int take = 10000)
        {
            // CSV export limit: filter'a güvenmiyoruz, max 50k satır.
            take = Math.Clamp(take, 1, 50000);

            var query = _context.ActivityLogs.AsQueryable();
            if (!string.IsNullOrWhiteSpace(activityType))
                query = query.Where(x => x.ActivityType == activityType);
            if (!string.IsNullOrWhiteSpace(severity))
                query = query.Where(x => x.Severity == severity);
            if (success.HasValue)
                query = query.Where(x => x.Success == success.Value);
            if (!string.IsNullOrWhiteSpace(username))
                query = query.Where(x => x.Username != null && x.Username.Contains(username));
            if (from.HasValue)
                query = query.Where(x => x.CreatedAt >= from.Value);
            if (to.HasValue)
                query = query.Where(x => x.CreatedAt <= to.Value);
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(x => x.Message.Contains(q) || (x.Username != null && x.Username.Contains(q)));

            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Take(take)
                .ToListAsync();

            var sb = new StringBuilder();
            // Excel'de Türkçe karakterler bozulmasın diye UTF-8 BOM
            sb.Append('﻿');
            sb.AppendLine("Id,CreatedAt,ActivityType,EntityType,Severity,Success,Username,UserId,DepartmentId,IpAddress,Message");
            foreach (var x in items)
            {
                sb.Append(x.Id).Append(',');
                sb.Append(x.CreatedAt.ToString("o", CultureInfo.InvariantCulture)).Append(',');
                sb.Append(EscapeCsv(x.ActivityType)).Append(',');
                sb.Append(EscapeCsv(x.EntityType)).Append(',');
                sb.Append(EscapeCsv(x.Severity)).Append(',');
                sb.Append(x.Success ? "true" : "false").Append(',');
                sb.Append(EscapeCsv(x.Username)).Append(',');
                sb.Append(x.UserId?.ToString() ?? string.Empty).Append(',');
                sb.Append(x.DepartmentId?.ToString() ?? string.Empty).Append(',');
                sb.Append(EscapeCsv(x.IpAddress)).Append(',');
                sb.Append(EscapeCsv(x.Message));
                sb.Append('\n');
            }

            var bytes = Encoding.UTF8.GetBytes(sb.ToString());
            var fileName = $"audit-logs-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv";
            return File(bytes, "text/csv; charset=utf-8", fileName);
        }

        /// <summary>RFC 4180 CSV escape: virgül, çift-tırnak veya newline içeren değerleri "" ile sarar.</summary>
        private static string EscapeCsv(string? value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            var needsQuoting = value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0;
            var escaped = value.Replace("\"", "\"\"");
            return needsQuoting ? $"\"{escaped}\"" : escaped;
        }
    }
}
