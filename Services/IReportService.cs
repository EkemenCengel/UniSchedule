using Services.Models;

namespace Services
{
    public interface IReportService
    {
        Task<IReadOnlyCollection<RoomUsageReportItemModel>> GetRoomUsageAsync(int? semesterId, CancellationToken cancellationToken = default);
        Task<IReadOnlyCollection<InstructorWorkloadReportItemModel>> GetWorkloadAsync(int? semesterId, CancellationToken cancellationToken = default);
        Task<IReadOnlyCollection<DensityReportItemModel>> GetDensityAsync(int? semesterId, CancellationToken cancellationToken = default);
        Task<DashboardSummaryModel> GetDashboardAsync(int? semesterId, CancellationToken cancellationToken = default);
    }
}
