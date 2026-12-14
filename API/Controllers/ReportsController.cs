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
    // Gösterge paneli tüm personele açık (Student hariç); diğer raporlar ManageAcademicData
    // policy'leriyle override eder. (Kalite denetimi: SEC-03)
    [Authorize(Policy = "InstructorPortal")]
    public class ReportsController : ControllerBase
    {
        private readonly IReportService _reportService;
        private readonly ICurrentUserContext _currentUser;
        private readonly AppDbContext _context;

        public ReportsController(IReportService reportService, ICurrentUserContext currentUser, AppDbContext context)
        {
            _reportService = reportService;
            _currentUser = currentUser;
            _context = context;
        }

        [HttpGet("dashboard")]
        public async Task<ActionResult<DashboardSummaryContract>> GetDashboard([FromQuery] int? semesterId)
        {
            var summary = await _reportService.GetDashboardAsync(semesterId);
            return Ok(new DashboardSummaryContract(
                summary.ActiveSemesterName,
                summary.DepartmentCount,
                summary.CourseCount,
                summary.InstructorCount,
                summary.RoomCount,
                summary.OfferingCount,
                summary.LatestSchedule == null
                    ? null
                    : new ScheduleSummaryContract(
                        summary.LatestSchedule.ScheduleId,
                        summary.LatestSchedule.SemesterId,
                        summary.LatestSchedule.Status,
                        summary.LatestSchedule.HardViolations,
                        summary.LatestSchedule.SoftScore,
                        summary.LatestSchedule.SolveDuration,
                        summary.LatestSchedule.IsFeasible,
                        summary.LatestSchedule.EntryCount,
                        summary.LatestSchedule.CreatedAt,
                        summary.LatestSchedule.PublishedAt,
                        Array.Empty<PreflightItemContract>(),
                        summary.LatestSchedule.Name),
                summary.RecentActivities.Select(x => new ActivityItemContract(x.Id, x.Message, x.ActivityType, x.CreatedAt))));
        }

        [HttpGet("room-usage")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<IEnumerable<RoomUsageReportItem>>> GetRoomUsage([FromQuery] int? semesterId)
        {
            var items = await _reportService.GetRoomUsageAsync(semesterId);
            return Ok(items.Select(x => new RoomUsageReportItem(x.RoomId, x.RoomCode, x.RoomName, x.OccupiedSlots, x.TotalSlots, x.UsageRate)));
        }

        [HttpGet("workload")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<IEnumerable<WorkloadReportItem>>> GetWorkload([FromQuery] int? semesterId)
        {
            var items = await _reportService.GetWorkloadAsync(semesterId);
            // Cross-dept koruma: bölüm-scoped kullanıcı (DC) yalnız kendi bölümünün öğretim
            // elemanlarının iş yükünü görür. Root/SuperAdmin tüm üniversiteyi görmeye devam eder.
            // (Oda kullanımı ve yoğunluk paylaşılan/aggregate kaynaklar olduğundan global bırakıldı.)
            if (!_currentUser.IsCrossDepartmentScope() && _currentUser.DepartmentId.HasValue)
            {
                var deptId = _currentUser.DepartmentId.Value;
                var ownInstructorIds = new HashSet<int>(await _context.Instructors
                    .Where(i => i.DepartmentId == deptId)
                    .Select(i => i.Id)
                    .ToListAsync());
                items = items.Where(x => ownInstructorIds.Contains(x.InstructorId)).ToList();
            }
            return Ok(items.Select(x => new WorkloadReportItem(x.InstructorId, x.InstructorName, x.TotalSessions, x.TotalHours, x.DistinctCourses)));
        }

        [HttpGet("density")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<IEnumerable<DensityReportItem>>> GetDensity([FromQuery] int? semesterId)
        {
            var items = await _reportService.GetDensityAsync(semesterId);
            return Ok(items.Select(x => new DensityReportItem(x.TimeSlotId, x.DayOfWeek.ToString(), $"{x.StartTime:hh\\:mm}-{x.EndTime:hh\\:mm}", x.OccupiedCount)));
        }
    }
}
