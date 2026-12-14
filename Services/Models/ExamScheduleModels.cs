using System;
using System.Collections.Generic;

namespace Services.Models
{
    public class ExamSolveRequestModel
    {
        public int? SemesterId { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public int MinGapDays { get; set; } = 1;
        public int SolveTimeoutSeconds { get; set; } = 120;

        // Opsiyonel kullanıcı dostu sınav programı adı (senaryo adı). Boşsa otomatik tarih-adı kullanılır.
        public string? Name { get; set; }

        // Opsiyonel sınav türü filtresi: "Vize" | "Final" | "Butunleme". Boş/null → tüm türler (eski davranış).
        // Dolu ise yalnızca o tür planlanır ve ders başına TEK sınav üretilir (Vize/Final karışmaz).
        public string? ExamType { get; set; }

        // Opsiyonel offering-subset: null veya boş → eski davranış (dönemin TÜM sınavları).
        // Dolu ise yalnızca seçilen offering'lerin sınavları çözülür. Güvenlik: subset YALNIZCA
        // daraltır; mevcut department-scope filtresi korunur (yabancı offering id'si gönderilse bile
        // dept .Where eler).
        public List<int>? OfferingIds { get; set; }
    }

    // Sınav oturumunu taşıma isteği: yeni tarih + yeni zaman dilimi.
    public class ExamMoveRequestModel
    {
        public int ExamSessionId { get; set; }
        public DateOnly NewDate { get; set; }
        public int NewTimeSlotId { get; set; }
    }

    public class ExamScenarioListItemModel
    {
        public int ScenarioId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Status { get; set; } = "draft";
        public DateTime CreatedAt { get; set; }
        public int ExamCount { get; set; }
        public bool IsFeasible { get; set; }
    }

    public class ExamSolveSummaryModel
    {
        public int ScenarioId { get; set; }
        public string? Name { get; set; }
        public int SemesterId { get; set; }
        public int TotalExams { get; set; }
        public int AssignedExams { get; set; }
        public int TotalRoomAllocations { get; set; }
        public double SolveDuration { get; set; }
        public bool IsFeasible { get; set; }
        public IReadOnlyCollection<string> Messages { get; set; } = Array.Empty<string>();
    }

    public class ExamPreflightResultModel
    {
        public bool CanSolve => Issues.Count == 0;
        public List<PreflightIssueModel> Issues { get; set; } = new();
    }

    public class ExamScheduleCellModel
    {
        public int ExamSessionId { get; set; }
        public int ExamId { get; set; }
        public DateOnly ExamDate { get; set; }
        public int TimeSlotId { get; set; }
        public string CourseCode { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public string ExamType { get; set; } = string.Empty;
        public short DurationMinutes { get; set; }
        public string InstructorName { get; set; } = string.Empty;
        public string StudentGroupCode { get; set; } = string.Empty;
        public DayOfWeek DayOfWeek { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public IReadOnlyCollection<ExamRoomAllocationModel> Rooms { get; set; } = Array.Empty<ExamRoomAllocationModel>();
    }

    public class ExamRoomAllocationModel
    {
        public int ExamRoomId { get; set; }
        public string RoomCode { get; set; } = string.Empty;
        public short AllocatedStudents { get; set; }
        // Atanan gözetmenler — önceden hiçbir sınav görünümünde gösterilmiyordu. (Denetim: EXAM-01)
        public IReadOnlyCollection<ExamProctorModel> Proctors { get; set; } = Array.Empty<ExamProctorModel>();
    }

    public class ExamProctorModel
    {
        public string InstructorName { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }

    public class ProctorAssignmentResultModel
    {
        public int ScenarioId { get; set; }
        public int TotalRooms { get; set; }
        public int AssignedProctors { get; set; }
        public int ChiefProctors { get; set; }
        public int RegularProctors { get; set; }
        public IReadOnlyCollection<string> Warnings { get; set; } = Array.Empty<string>();
    }

    public class ExamScheduleViewModel
    {
        public int ScenarioId { get; set; }
        public int SemesterId { get; set; }
        public string ViewType { get; set; } = string.Empty;
        public int FilterId { get; set; }
        public IReadOnlyCollection<ExamScheduleCellModel> Items { get; set; } = Array.Empty<ExamScheduleCellModel>();
    }
}
