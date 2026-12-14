using System.ComponentModel.DataAnnotations;
using Entities;
using Entities.Enums;

namespace API.DTOs
{
    // CourseDepartment DTOs
    public record CourseDepartmentDto(
        int Id,
        int CourseId,
        string CourseCode,
        string CourseName,
        int DepartmentId,
        string DepartmentName
    );

    public class CourseDepartmentCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Ders seçimi zorunludur.")]
        public int CourseId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Bölüm seçimi zorunludur.")]
        public int DepartmentId { get; set; }
    }

    // CourseEquivalence DTOs
    public record CourseEquivalenceDto(
        int Id,
        int CourseId1,
        string CourseCode1,
        string CourseName1,
        int CourseId2,
        string CourseCode2,
        string CourseName2,
        string EquivalenceType
    );

    public class CourseEquivalenceCreateDto
    {
        [Required]
        public int CourseId1 { get; set; }

        [Required]
        public int CourseId2 { get; set; }

        public EquivalenceType EquivalenceType { get; set; } = EquivalenceType.Intibak;
    }

    public static class CourseRelationshipMapping
    {
        public static CourseDepartmentDto ToDto(this CourseDepartment entity)
        {
            return new CourseDepartmentDto(
                entity.Id,
                entity.CourseId,
                entity.Course?.Code ?? string.Empty,
                entity.Course?.Name ?? string.Empty,
                entity.DepartmentId,
                entity.Department?.Name ?? string.Empty
            );
        }

        public static CourseEquivalenceDto ToDto(this CourseEquivalence entity)
        {
            return new CourseEquivalenceDto(
                entity.Id,
                entity.CourseId1,
                entity.Course1?.Code ?? string.Empty,
                entity.Course1?.Name ?? string.Empty,
                entity.CourseId2,
                entity.Course2?.Code ?? string.Empty,
                entity.Course2?.Name ?? string.Empty,
                entity.EquivalenceType.ToString()
            );
        }
    }
}
