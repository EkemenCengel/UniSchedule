using System.ComponentModel.DataAnnotations;
using Entities;
using Entities.Enums;

namespace API.DTOs
{
    public record AcademicTermDto(
        int Id,
        int UniversityId,
        string UniversityName,
        string Name,
        string SemesterType,
        DateOnly StartDate,
        DateOnly EndDate,
        bool IsActive,
        int? ClonedFromTermId,
        int ScenarioCount
    );

    public class AcademicTermCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Üniversite seçimi zorunludur.")]
        public int UniversityId { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public SemesterPeriod SemesterType { get; set; } = SemesterPeriod.Guz;

        [Required]
        public DateOnly StartDate { get; set; }

        [Required]
        public DateOnly EndDate { get; set; }

        public bool IsActive { get; set; }

        public int? ClonedFromTermId { get; set; }
    }

    public class AcademicTermCloneDto
    {
        [Required]
        public string NewName { get; set; } = string.Empty;
    }

    public static class AcademicTermMapping
    {
        public static AcademicTermDto ToDto(this AcademicTerm entity)
        {
            return new AcademicTermDto(
                entity.Id,
                entity.UniversityId,
                entity.University?.Name ?? string.Empty,
                entity.Name,
                entity.SemesterType.ToString(),
                entity.StartDate,
                entity.EndDate,
                entity.IsActive,
                entity.ClonedFromTermId,
                entity.ScheduleScenarios?.Count ?? 0
            );
        }

        public static void UpdateFromDto(this AcademicTerm entity, AcademicTermCreateDto dto)
        {
            entity.UniversityId = dto.UniversityId;
            entity.Name = dto.Name;
            entity.SemesterType = dto.SemesterType;
            entity.StartDate = dto.StartDate;
            entity.EndDate = dto.EndDate;
            entity.IsActive = dto.IsActive;
        }
    }
}
