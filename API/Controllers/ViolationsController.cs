using API.Contracts;
using API.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Repositories.Data;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    // İhlal verileri operasyoneldir: yalnızca akademik veriyi yönetenler (koordinatör+) okur/dışa
    // aktarır; öğrenci/öğretim elemanı erişemez (/violations sayfası da ManageAcademicData). (Denetim: SEC-03)
    [Authorize(Policy = "ManageAcademicData")]
    public class ViolationsController : ControllerBase
    {
        private readonly IScheduleService _scheduleService;
        private readonly ICurrentUserContext _currentUser;
        private readonly AppDbContext _context;

        public ViolationsController(IScheduleService scheduleService, ICurrentUserContext currentUser, AppDbContext context)
        {
            _scheduleService = scheduleService;
            _currentUser = currentUser;
            _context = context;
        }

        // Cross-dept koruma: bölüm-scoped kullanıcı (DC) yalnız kendi bölümünün offering'lerine
        // bağlı ihlalleri görür. Root/SuperAdmin (cross-dept) için null = tüm üniversite.
        private async Task<HashSet<int>?> GetOwnDeptOfferingIdsAsync()
        {
            if (_currentUser.IsCrossDepartmentScope() || !_currentUser.DepartmentId.HasValue)
                return null;
            var deptId = _currentUser.DepartmentId.Value;
            return new HashSet<int>(await _context.Offerings
                .Where(o => o.Course.DepartmentId == deptId)
                .Select(o => o.Id)
                .ToListAsync());
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> Get([FromQuery] int? scheduleId, [FromQuery] int? semesterId)
        {
            var items = await _scheduleService.GetViolationsAsync(scheduleId, semesterId);
            var ownOfferings = await GetOwnDeptOfferingIdsAsync();
            if (ownOfferings != null)
                items = items.Where(v => v.OfferingId == null || ownOfferings.Contains(v.OfferingId.Value)).ToList();
            return Ok(items.Select(v => new
            {
                v.Id,
                v.ScheduleId,
                v.ConstraintId,
                v.OfferingId,
                v.Description,
                v.Penalty,
                type = v.Type.ToString(),
                constraintName = v.Constraint?.Name
            }));
        }

        [HttpGet("summary")]
        public async Task<ActionResult<object>> GetSummary([FromQuery] int? scheduleId, [FromQuery] int? semesterId)
        {
            var summary = await _scheduleService.GetViolationSummaryAsync(scheduleId, semesterId);
            return Ok(summary);
        }

        [HttpGet("export")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<IActionResult> Export([FromQuery] int? scheduleId, [FromQuery] int? semesterId)
        {
            var items = await _scheduleService.GetViolationsAsync(scheduleId, semesterId);
            var ownOfferings = await GetOwnDeptOfferingIdsAsync();
            if (ownOfferings != null)
                items = items.Where(v => v.OfferingId == null || ownOfferings.Contains(v.OfferingId.Value)).ToList();
            var lines = new List<string> { "Id,ScheduleId,ConstraintId,OfferingId,Description,Penalty,Type" };
            lines.AddRange(items.Select(v => $"{v.Id},{v.ScheduleId},{v.ConstraintId},{v.OfferingId},{Escape(v.Description)},{v.Penalty},{v.Type}"));
            return File(System.Text.Encoding.UTF8.GetBytes(string.Join(Environment.NewLine, lines)), "text/csv", "violations.csv");
        }

        private static string Escape(string value) => '"' + value.Replace("\"", "\"\"") + '"';
    }
}
