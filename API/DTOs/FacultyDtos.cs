using System.ComponentModel.DataAnnotations;
using Entities;

namespace API.DTOs
{
    public record FacultyDto(
        int Id,
        int UniversityId,
        string UniversityName,
        string Code,
        string Name,
        int DepartmentCount,
        int RoomCount
    );

    public class FacultyCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Üniversite seçimi zorunludur.")]
        public int UniversityId { get; set; }

        [Required, MaxLength(20)]
        public string Code { get; set; } = string.Empty;

        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;
    }

    public static class FacultyMapping
    {
        public static FacultyDto ToDto(this Faculty entity)
        {
            return new FacultyDto(
                entity.Id,
                entity.UniversityId,
                entity.University?.Name ?? string.Empty,
                entity.Code,
                entity.Name,
                entity.Departments?.Count ?? 0,
                entity.Rooms?.Count ?? 0
            );
        }

        public static void UpdateFromDto(this Faculty entity, FacultyCreateDto dto)
        {
            entity.UniversityId = dto.UniversityId;
            entity.Code = dto.Code;
            entity.Name = dto.Name;
        }
    }
}
