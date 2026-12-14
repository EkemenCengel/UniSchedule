using System;
using System.Collections.Generic;

namespace Services.Models
{
    public class RoomUsageReportItemModel
    {
        public int RoomId { get; set; }
        public string RoomCode { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;
        public int OccupiedSlots { get; set; }
        public int TotalSlots { get; set; }
        public double UsageRate { get; set; }
    }

    public class InstructorWorkloadReportItemModel
    {
        public int InstructorId { get; set; }
        public string InstructorName { get; set; } = string.Empty;
        public int TotalSessions { get; set; }
        public int TotalHours { get; set; }
        public int DistinctCourses { get; set; }
    }

    public class DensityReportItemModel
    {
        public int TimeSlotId { get; set; }
        public DayOfWeek DayOfWeek { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int OccupiedCount { get; set; }
    }

    public class ActivityItemModel
    {
        public int Id { get; set; }
        public string ActivityType { get; set; } = string.Empty;
        public string EntityType { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class DashboardSummaryModel
    {
        public string? ActiveSemesterName { get; set; }
        public int DepartmentCount { get; set; }
        public int CourseCount { get; set; }
        public int InstructorCount { get; set; }
        public int RoomCount { get; set; }
        public int OfferingCount { get; set; }
        public ScheduleSummaryModel? LatestSchedule { get; set; }
        public IReadOnlyCollection<ActivityItemModel> RecentActivities { get; set; } = Array.Empty<ActivityItemModel>();
    }
}
