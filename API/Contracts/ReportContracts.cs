namespace API.Contracts
{
    public record RoomUsageReportItem(
        int RoomId,
        string RoomCode,
        string RoomName,
        int OccupiedSlots,
        int TotalSlots,
        double UsageRate);

    public record WorkloadReportItem(
        int InstructorId,
        string InstructorName,
        int TotalSessions,
        int TotalHours,
        int DistinctCourses);

    public record DensityReportItem(
        int TimeSlotId,
        string Day,
        string TimeRange,
        int ScheduledCount);

    public record DashboardSummaryContract(
        string? ActiveSemesterName,
        int DepartmentCount,
        int CourseCount,
        int InstructorCount,
        int RoomCount,
        int OfferingCount,
        ScheduleSummaryContract? LatestSchedule,
        IEnumerable<ActivityItemContract> Activities);

    public record ActivityItemContract(int Id, string Text, string Type, DateTime CreatedAt);
}
