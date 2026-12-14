using System.ComponentModel.DataAnnotations;
using Entities;

namespace API.DTOs
{
    public record DepartmentDto(
        int Id,
        string Code,
        string Name,
        int? FacultyId,
        string? Faculty,
        int CourseCount,
        int InstructorCount,
        int StudentGroupCount
    );

    public class DepartmentCreateDto
    {
        [Required, MaxLength(10)]
        public string Code { get; set; } = string.Empty;

        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        // NOT: Önceden burada serbest-metin "Faculty" (string) alanı vardı; ama
        // Department.Faculty özelliğinin setter'ı no-op (set { }) olduğundan, formda
        // yazılan fakülte adı SESSİZCE yok sayılıyordu (gizli bug). Artık bölüm,
        // gerçek FacultyId FK'sı üzerinden bir fakülteye bağlanır (dropdown'dan seçilir).
        // ZORUNLU: her bölüm bir fakülteye (dolayısıyla bir üniversiteye) bağlı olmalı —
        // fakültesiz "başıboş" bölüm oluşturulması engellenir.
        [Required(ErrorMessage = "Fakülte seçimi zorunludur.")]
        public int? FacultyId { get; set; }
    }

    public static class DepartmentMapping
    {
        public static DepartmentDto ToDto(this Department entity)
        {
            return new DepartmentDto(
                entity.Id,
                entity.Code,
                entity.Name,
                entity.FacultyId,
                // entity.Faculty getter'ı FacultyEntity?.Name döner → repo'da
                // Include(d => d.FacultyEntity) yapıldığı için ad dolu gelir.
                string.IsNullOrWhiteSpace(entity.Faculty) ? null : entity.Faculty,
                entity.Courses?.Count ?? 0,
                entity.Instructors?.Count ?? 0,
                entity.StudentGroups?.Count ?? 0
            );
        }

        public static void UpdateFromDto(this Department entity, DepartmentCreateDto dto)
        {
            entity.Code = dto.Code;
            entity.Name = dto.Name;
            entity.FacultyId = dto.FacultyId;
        }
    }
}
