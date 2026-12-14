using Entities;
using Services.Models;

namespace Services
{
    public interface IScheduleService
    {
        // Sweep #19: actorDepartmentId artık scope için kullanılıyor; null ise tüm üniversite,
        // dolu ise yalnızca o bölümün açılan dersleri/sınavları çözülür.
        // offeringIds: opsiyonel offering-subset. null/boş → tüm dönem; dolu → yalnızca seçilenler (dept-scope korunur, sadece daraltır).
        Task<SchedulePreflightResultModel> PreflightAsync(int? semesterId, int? actorDepartmentId = null, IEnumerable<int>? offeringIds = null, CancellationToken cancellationToken = default);
        Task<ScheduleSummaryModel> SolveAsync(ScheduleSolveRequestModel request, string? actorUserId, int? actorDepartmentId, CancellationToken cancellationToken = default);
        Task<ScheduleSummaryModel?> GetStatusAsync(int? semesterId, CancellationToken cancellationToken = default);
        Task<ScheduleSummaryModel> SaveDraftAsync(int? semesterId, string? actorUserId, int? actorDepartmentId, CancellationToken cancellationToken = default);
        Task<ScheduleSummaryModel> PublishAsync(int? scheduleId, int? semesterId, string? actorUserId, int? actorDepartmentId, CancellationToken cancellationToken = default);
        Task<ScheduleViewModel> GetByGroupAsync(int groupId, int? semesterId, int? scheduleId = null, CancellationToken cancellationToken = default);
        Task<ScheduleViewModel> GetByInstructorAsync(int instructorId, int? semesterId, int? scheduleId = null, CancellationToken cancellationToken = default);
        Task<ScheduleViewModel> GetByRoomAsync(int roomId, int? semesterId, int? scheduleId = null, CancellationToken cancellationToken = default);
        // Tüm çizelge (filtresiz genel görünüm): en son üretilen çizelgenin BÜTÜN kayıtlarını döner.
        // scheduleId verilirse o belirli çizelge gösterilir (isimden seçim).
        Task<ScheduleViewModel> GetFullAsync(int? semesterId, int? scheduleId = null, CancellationToken cancellationToken = default);
        // Bölüm bazlı görünüm: bir bölümün TÜM çizelgesi (tüm grupları birlikte).
        Task<ScheduleViewModel> GetByDepartmentAsync(int departmentId, int? semesterId, int? scheduleId = null, CancellationToken cancellationToken = default);
        // Kayıtlı çizelgeleri (arşivlenmiş dahil) isim/tarih ile listeler → kullanıcı isminden seçebilsin.
        Task<IReadOnlyCollection<ScheduleListItemModel>> ListSchedulesAsync(int? semesterId, CancellationToken cancellationToken = default);
        // Kayıtlı bir çizelgeyi sil (soft-delete → listeden kalkar).
        Task DeleteScheduleAsync(int scheduleId, string? actorUserId, int? actorDepartmentId, CancellationToken cancellationToken = default);
        Task<ValidateMoveResultModel> ValidateMoveAsync(ValidateMoveRequestModel request, CancellationToken cancellationToken = default);
        Task<ScheduleSummaryModel> MoveAsync(ValidateMoveRequestModel request, string? actorUserId, int? actorDepartmentId, CancellationToken cancellationToken = default);
        Task<IReadOnlyCollection<Violation>> GetViolationsAsync(int? scheduleId, int? semesterId, CancellationToken cancellationToken = default);
        Task<ViolationSummaryModel> GetViolationSummaryAsync(int? scheduleId, int? semesterId, CancellationToken cancellationToken = default);
        Task<byte[]> ExportScheduleExcelAsync(int? scheduleId, int? semesterId, string viewType, int? filterId, CancellationToken cancellationToken = default);
        Task<byte[]> ExportSchedulePdfAsync(int? scheduleId, int? semesterId, string viewType, int? filterId, CancellationToken cancellationToken = default);
    }
}
