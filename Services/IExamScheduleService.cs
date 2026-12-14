using Services.Models;

namespace Services
{
    public interface IExamScheduleService
    {
        // Sweep #19: actorDepartmentId — null ise tüm üniversite, dolu ise yalnızca o bölümün sınavları.
        // offeringIds — opsiyonel offering-subset; null/boş ise dönemin tüm sınavları, dolu ise yalnızca
        // seçilen offering'lerin sınavları (subset yalnız daraltır, dept-scope korunur).
        Task<ExamPreflightResultModel> PreflightAsync(int? semesterId, int? actorDepartmentId = null, IEnumerable<int>? offeringIds = null, string? examType = null, CancellationToken cancellationToken = default);
        Task<ExamSolveSummaryModel> SolveAsync(ExamSolveRequestModel request, string? actorUserId, int? actorDepartmentId, CancellationToken cancellationToken = default);
        Task<ExamScheduleViewModel> GetByGroupAsync(int groupId, int scenarioId, CancellationToken cancellationToken = default);
        Task<ExamScheduleViewModel> GetByInstructorAsync(int instructorId, int scenarioId, CancellationToken cancellationToken = default);
        Task<ExamScheduleViewModel> GetByRoomAsync(int roomId, int scenarioId, CancellationToken cancellationToken = default);
        // Filtresiz genel görünüm: senaryonun tüm sınavları (bölümün toplu programı).
        Task<ExamScheduleViewModel> GetFullAsync(int scenarioId, CancellationToken cancellationToken = default);
        // Bölüm bazlı görünüm: bir bölümün tüm sınavları.
        Task<ExamScheduleViewModel> GetByDepartmentAsync(int departmentId, int scenarioId, CancellationToken cancellationToken = default);
        // Dışa aktarım (PDF/Excel) — viewType/filterId boş/all ise tüm senaryo.
        Task<byte[]> ExportExcelAsync(int scenarioId, string? viewType, int? filterId, CancellationToken cancellationToken = default);
        Task<byte[]> ExportPdfAsync(int scenarioId, string? viewType, int? filterId, CancellationToken cancellationToken = default);
        // Sınav oturumunu yeni tarih+zaman dilimine taşır (çakışma kontrolüyle).
        Task MoveSessionAsync(ExamMoveRequestModel request, string? actorUserId, int? actorDepartmentId, CancellationToken cancellationToken = default);
        Task<ProctorAssignmentResultModel> AutoAssignProctorsAsync(int scenarioId, string? actorUserId, int? actorDepartmentId, CancellationToken cancellationToken = default);
        // Kayıtlı sınav senaryolarının listesi (isimden seçim için).
        Task<IReadOnlyCollection<ExamScenarioListItemModel>> ListScenariosAsync(int? semesterId, CancellationToken cancellationToken = default);
    }
}
