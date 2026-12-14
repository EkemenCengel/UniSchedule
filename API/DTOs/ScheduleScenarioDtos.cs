using System.ComponentModel.DataAnnotations;
using Entities;

namespace API.DTOs
{
    public record ScheduleScenarioDto(
        int Id,
        int TermId,
        string TermName,
        string Name,
        string Status,
        int? TotalPenalty,
        int? HardViolations,
        DateTime? ApprovedAt,
        bool Locked,
        int AssignmentCount,
        DateTime CreatedAt
    );

    public class ScheduleScenarioCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Dönem seçimi zorunludur.")]
        public int TermId { get; set; }

        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;
    }

    public static class ScheduleScenarioMapping
    {
        public static ScheduleScenarioDto ToDto(this ScheduleScenario entity)
        {
            return new ScheduleScenarioDto(
                entity.Id,
                entity.TermId,
                entity.Term?.Name ?? string.Empty,
                entity.Name,
                entity.Status.ToString(),
                entity.TotalPenalty,
                entity.HardViolations,
                entity.ApprovedAt,
                entity.Locked,
                // Ders senaryosu → Assignments; sınav senaryosu → ExamSessions. (Denetim: SCEN-02)
                (entity.Assignments?.Count ?? 0) + (entity.ExamSessions?.Count ?? 0),
                entity.CreatedAt
            );
        }

        public static void UpdateFromDto(this ScheduleScenario entity, ScheduleScenarioCreateDto dto)
        {
            entity.TermId = dto.TermId;
            entity.Name = dto.Name;
        }
    }
}
