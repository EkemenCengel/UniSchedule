using Microsoft.EntityFrameworkCore;
using Repositories.Data;
using Services.Models;

namespace Services
{
    public class ReportService : IReportService
    {
        private readonly AppDbContext _context;
        private readonly IScheduleService _scheduleService;

        public ReportService(AppDbContext context, IScheduleService scheduleService)
        {
            _context = context;
            _scheduleService = scheduleService;
        }

        public async Task<IReadOnlyCollection<RoomUsageReportItemModel>> GetRoomUsageAsync(int? semesterId, CancellationToken cancellationToken = default)
        {
            var schedule = await GetScheduleAsync(semesterId, cancellationToken);
            if (schedule == null)
            {
                return Array.Empty<RoomUsageReportItemModel>();
            }

            var totalSlots = await _context.TimeSlots.CountAsync(cancellationToken);
            var entries = await _context.ScheduleEntries
                .Include(e => e.Room)
                .Where(e => e.ScheduleId == schedule.Id)
                .ToListAsync(cancellationToken);

            return entries
                .GroupBy(e => new { e.RoomId, e.Room.Code, e.Room.Name })
                .Select(g => new RoomUsageReportItemModel
                {
                    RoomId = g.Key.RoomId,
                    RoomCode = g.Key.Code,
                    RoomName = g.Key.Name,
                    OccupiedSlots = g.Count(),
                    TotalSlots = totalSlots,
                    UsageRate = totalSlots == 0 ? 0 : Math.Round((double)g.Count() / totalSlots * 100, 2)
                })
                .OrderByDescending(x => x.UsageRate)
                .ToList();
        }

        public async Task<IReadOnlyCollection<InstructorWorkloadReportItemModel>> GetWorkloadAsync(int? semesterId, CancellationToken cancellationToken = default)
        {
            var schedule = await GetScheduleAsync(semesterId, cancellationToken);
            if (schedule == null)
            {
                return Array.Empty<InstructorWorkloadReportItemModel>();
            }

            var entries = await _context.ScheduleEntries
                .Include(e => e.Offering).ThenInclude(o => o.Instructor)
                .Include(e => e.Offering).ThenInclude(o => o.Course)
                .Where(e => e.ScheduleId == schedule.Id)
                .ToListAsync(cancellationToken);

            return entries
                .GroupBy(e => new { e.Offering.InstructorId, Name = e.Offering.Instructor.FullName })
                .Select(g => new InstructorWorkloadReportItemModel
                {
                    InstructorId = g.Key.InstructorId,
                    InstructorName = g.Key.Name,
                    TotalSessions = g.Select(x => new { x.OfferingId, x.SessionNumber }).Distinct().Count(),
                    TotalHours = g.Count(),
                    DistinctCourses = g.Select(x => x.Offering.CourseId).Distinct().Count()
                })
                .OrderByDescending(x => x.TotalHours)
                .ToList();
        }

        public async Task<IReadOnlyCollection<DensityReportItemModel>> GetDensityAsync(int? semesterId, CancellationToken cancellationToken = default)
        {
            var schedule = await GetScheduleAsync(semesterId, cancellationToken);
            if (schedule == null)
            {
                return Array.Empty<DensityReportItemModel>();
            }

            var entries = await _context.ScheduleEntries
                .Include(e => e.TimeSlot)
                .Where(e => e.ScheduleId == schedule.Id)
                .ToListAsync(cancellationToken);

            return entries
                .GroupBy(e => new { e.TimeSlotId, e.TimeSlot.DayOfWeek, e.TimeSlot.StartTime, e.TimeSlot.EndTime })
                .Select(g => new DensityReportItemModel
                {
                    TimeSlotId = g.Key.TimeSlotId,
                    DayOfWeek = g.Key.DayOfWeek,
                    StartTime = g.Key.StartTime,
                    EndTime = g.Key.EndTime,
                    OccupiedCount = g.Count()
                })
                .OrderBy(x => x.DayOfWeek)
                .ThenBy(x => x.StartTime)
                .ToList();
        }

        public async Task<DashboardSummaryModel> GetDashboardAsync(int? semesterId, CancellationToken cancellationToken = default)
        {
            var activeSemester = semesterId.HasValue
                ? await _context.Semesters.FirstOrDefaultAsync(s => s.Id == semesterId.Value, cancellationToken)
                : await _context.Semesters.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);

            var latestSchedule = await _scheduleService.GetStatusAsync(activeSemester?.Id, cancellationToken);
            var recentActivities = await _context.ActivityLogs
                .OrderByDescending(x => x.CreatedAt)
                .Take(8)
                .Select(x => new ActivityItemModel
                {
                    Id = x.Id,
                    ActivityType = x.ActivityType,
                    EntityType = x.EntityType,
                    Message = x.Message,
                    CreatedAt = x.CreatedAt
                })
                .ToListAsync(cancellationToken);

            return new DashboardSummaryModel
            {
                ActiveSemesterName = activeSemester?.Name,
                DepartmentCount = await _context.Departments.CountAsync(cancellationToken),
                CourseCount = await _context.Courses.CountAsync(cancellationToken),
                InstructorCount = await _context.Instructors.CountAsync(cancellationToken),
                RoomCount = await _context.Rooms.CountAsync(cancellationToken),
                OfferingCount = await _context.Offerings.CountAsync(cancellationToken),
                LatestSchedule = latestSchedule,
                RecentActivities = recentActivities
            };
        }

        private async Task<Entities.Schedule?> GetScheduleAsync(int? semesterId, CancellationToken cancellationToken)
        {
            var resolvedSemesterId = semesterId ?? (await _context.Semesters.Where(s => s.IsActive).Select(s => s.Id).FirstOrDefaultAsync(cancellationToken));
            if (resolvedSemesterId == 0)
            {
                return null;
            }

            return await _context.Schedules
                .Where(s => s.SemesterId == resolvedSemesterId)
                .OrderByDescending(s => s.Status == Entities.Enums.ScheduleStatus.Published)
                .ThenByDescending(s => s.PublishedAt)
                .ThenByDescending(s => s.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
