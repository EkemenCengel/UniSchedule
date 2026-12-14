using System;
using System.Collections.Generic;

namespace Services.Models
{
    public class ScheduleSolveRequestModel
    {
        public int? SemesterId { get; set; }
        public bool PublishAfterSolve { get; set; }
        public bool OverwriteExistingDraft { get; set; } = true;

        // Opsiyonel offering-subset: null/boş → eski davranış (tüm dönem),
        // dolu → yalnızca seçilen offering'ler (dept-scope filtresi korunur, sadece daraltır).
        public List<int>? OfferingIds { get; set; }

        // Opsiyonel kullanıcı dostu çizelge adı.
        public string? Name { get; set; }
    }

    public class ScheduleSummaryModel
    {
        public int ScheduleId { get; set; }
        public int SemesterId { get; set; }
        public string? Name { get; set; }
        public string Status { get; set; } = "draft";
        public int HardViolations { get; set; }
        public int SoftScore { get; set; }
        public double SolveDuration { get; set; }
        public bool IsFeasible { get; set; }
        public int EntryCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? PublishedAt { get; set; }
        public IReadOnlyCollection<string> Messages { get; set; } = Array.Empty<string>();
    }

    public class ScheduleListItemModel
    {
        public int ScheduleId { get; set; }
        public string? Name { get; set; }
        public string Status { get; set; } = "draft";
        public DateTime CreatedAt { get; set; }
        public DateTime? PublishedAt { get; set; }
        public int EntryCount { get; set; }
        public bool IsFeasible { get; set; }
        public int HardViolations { get; set; }
    }

    public class ScheduleCellModel
    {
        public int EntryId { get; set; }
        public int SessionNumber { get; set; }
        public int OfferingId { get; set; }
        public int TimeSlotId { get; set; }
        public int RoomId { get; set; }
        public int InstructorId { get; set; }
        public int StudentGroupId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public string InstructorName { get; set; } = string.Empty;
        public string RoomCode { get; set; } = string.Empty;
        public string StudentGroupCode { get; set; } = string.Empty;
        public DayOfWeek DayOfWeek { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public bool IsManualEdit { get; set; }
    }

    public class ScheduleViewModel
    {
        public int ScheduleId { get; set; }
        public int SemesterId { get; set; }
        public string? Name { get; set; }
        public string Status { get; set; } = "draft";
        public bool IsFeasible { get; set; }
        public string ViewType { get; set; } = string.Empty;
        public int FilterId { get; set; }
        public IReadOnlyCollection<ScheduleCellModel> Items { get; set; } = Array.Empty<ScheduleCellModel>();
    }

    public class PreflightIssueModel
    {
        public string Code { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Severity { get; set; } = "error";
        public int? OfferingId { get; set; }
    }

    public class SchedulePreflightResultModel
    {
        public bool CanSolve => Issues.Count == 0;
        public List<PreflightIssueModel> Issues { get; set; } = new();
    }

    public class ValidateMoveRequestModel
    {
        public int ScheduleId { get; set; }
        public int EntryId { get; set; }
        public int NewTimeSlotId { get; set; }
        public int NewRoomId { get; set; }
    }

    public class ValidateMoveResultModel
    {
        public bool IsValid { get; set; }
        public IReadOnlyCollection<string> Violations { get; set; } = Array.Empty<string>();
        // Taşımayı engellemeyen uyarılar (ör. öğle arasına denk gelme). Frontend bunları yerelleştirip gösterir.
        public IReadOnlyCollection<string> Warnings { get; set; } = Array.Empty<string>();
    }

    public class ViolationSummaryModel
    {
        public int ScheduleId { get; set; }
        public int HardCount { get; set; }
        public int SoftCount { get; set; }
        public int SoftScore { get; set; }
        public string TopConstraint { get; set; } = string.Empty;
    }
}
