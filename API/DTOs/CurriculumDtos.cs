using System.ComponentModel.DataAnnotations;
using Entities;

namespace API.DTOs
{
    public record CurriculumDto(
        int Id,
        int ProgramId,
        string ProgramName,
        string DepartmentName,
        string Name,
        short StartYear,
        bool IsActive,
        int CourseCount,
        int StudentGroupCount
    );

    public class CurriculumCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Program seçimi zorunludur.")]
        public int ProgramId { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public short StartYear { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public static class CurriculumMapping
    {
        public static CurriculumDto ToDto(this Curriculum entity)
        {
            return new CurriculumDto(
                entity.Id,
                entity.ProgramId,
                entity.Program?.Name ?? string.Empty,
                entity.Program?.Department?.Name ?? string.Empty,
                entity.Name,
                entity.StartYear,
                entity.IsActive,
                entity.Courses?.Count ?? 0,
                entity.StudentGroups?.Count ?? 0
            );
        }

        public static void UpdateFromDto(this Curriculum entity, CurriculumCreateDto dto)
        {
            entity.ProgramId = dto.ProgramId;
            entity.Name = dto.Name;
            entity.StartYear = dto.StartYear;
            entity.IsActive = dto.IsActive;
        }
    }
}
