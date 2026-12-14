namespace API.Contracts
{
    public record PreflightItemContract(string Key, string Label, bool IsSuccess, string Message);

    public class ScheduleSolveRequest
    {
        public int? SemesterId { get; set; }
        public bool PublishAfterSolve { get; set; }
        public bool OverwriteExistingDraft { get; set; } = true;

        // Opsiyonel offering-subset: null/boş → eski davranış (tüm dönem),
        // dolu → yalnızca seçilen offering'ler (mevcut dept-scope filtresi yine korunur, sadece daraltır).
        public List<int>? OfferingIds { get; set; }

        // Opsiyonel kullanıcı dostu çizelge adı (ör. "Final taslağı"). Görüntüleme/özet ekranında gösterilir.
        public string? Name { get; set; }
    }

    public record ScheduleSummaryContract(
        int ScheduleId,
        int SemesterId,
        string Status,
        int HardViolations,
        int SoftScore,
        double SolveDuration,
        bool IsFeasible,
        int EntryCount,
        DateTime CreatedAt,
        DateTime? PublishedAt,
        IEnumerable<PreflightItemContract> PreflightChecks,
        string? Name = null);

    public record ScheduleCellContract(
        int EntryId,
        int OfferingId,
        int SessionNumber,
        string CourseCode,
        string CourseName,
        string InstructorName,
        string StudentGroupCode,
        string RoomCode,
        int TimeSlotId,
        string Day,
        string TimeRange,
        bool IsManualEdit,
        // RoomId manuel taşıma (drag-drop) için ŞART: grid sürüklerken bunu newRoomId olarak gönderir.
        // Eksik olunca newRoomId=NaN→0 gidiyor ve backend "derslik bulunamadı" diye taşımayı reddediyordu.
        int RoomId = 0);

    public record ScheduleViewContract(
        int ScheduleId,
        int SemesterId,
        string ViewType,
        int FilterId,
        string Status,
        bool IsFeasible,
        IEnumerable<ScheduleCellContract> Items,
        string? Name = null);

    public record ScheduleListItemContract(
        int ScheduleId,
        string? Name,
        string Status,
        DateTime CreatedAt,
        DateTime? PublishedAt,
        int EntryCount,
        bool IsFeasible,
        int HardViolations);

    public class ValidateMoveRequest
    {
        public int ScheduleId { get; set; }
        public int EntryId { get; set; }
        public int NewRoomId { get; set; }
        public int NewTimeSlotId { get; set; }
    }

    public record ValidateMoveResponse(bool IsValid, IEnumerable<string> Violations, IEnumerable<string> Warnings);
}
