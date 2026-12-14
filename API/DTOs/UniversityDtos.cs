using System.ComponentModel.DataAnnotations;
using Entities;

namespace API.DTOs
{
    public record UniversityDto(
        int Id,
        string Code,
        string Name,
        int FacultyCount
    );

    public class UniversityCreateDto
    {
        [Required, MaxLength(20)]
        public string Code { get; set; } = string.Empty;

        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;
    }

    public static class UniversityMapping
    {
        public static UniversityDto ToDto(this University entity)
        {
            return new UniversityDto(
                entity.Id,
                entity.Code,
                entity.Name,
                entity.Faculties?.Count ?? 0
            );
        }

        public static void UpdateFromDto(this University entity, UniversityCreateDto dto)
        {
            entity.Code = dto.Code;
            entity.Name = dto.Name;
        }
    }
}
