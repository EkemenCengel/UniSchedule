namespace API.DTOs
{
    public record ScheduleSummaryDto(
        string Status,
        int HardViolations,
        int SoftScore,
        double SolveDuration,
        bool IsFeasible
    );
}
