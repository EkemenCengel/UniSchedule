using System.ComponentModel.DataAnnotations;
using Entities;
using Entities.Enums;

namespace API.DTOs
{
    public record ProgramDto(
        int Id,
        int DepartmentId,
        string DepartmentName,
        string Name,
        string DegreeLevel,
        int CurriculumCount
    );

    public class ProgramCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Bölüm seçimi zorunludur.")]
        public int DepartmentId { get; set; }

        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public DegreeLevel DegreeLevel { get; set; } = DegreeLevel.Lisans;
    }

    public static class ProgramMapping
    {
        public static ProgramDto ToDto(this AcademicProgram entity)
        {
            return new ProgramDto(
                entity.Id,
                entity.DepartmentId,
                entity.Department?.Name ?? string.Empty,
                entity.Name,
                entity.DegreeLevel.ToString(),
                entity.Curricula?.Count ?? 0
            );
        }

        public static void UpdateFromDto(this AcademicProgram entity, ProgramCreateDto dto)
        {
            entity.DepartmentId = dto.DepartmentId;
            entity.Name = dto.Name;
            entity.DegreeLevel = dto.DegreeLevel;
        }
    }
}
