using System.ComponentModel.DataAnnotations;
using Entities;
using Entities.Enums;

namespace API.DTOs
{
    public record RoomDto(
        int Id,
        string Code,
        string Name,
        int Capacity,
        RoomType RoomType,
        string Building,
        int? FacultyId
    );

    public class RoomCreateDto
    {
        [Required, MaxLength(20)]
        public string Code { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Range(1, 1000)]
        public int Capacity { get; set; }

        public RoomType RoomType { get; set; } = RoomType.Classroom;

        // NOT: Önceden burada serbest-metin "Building" (string) alanı vardı. Kullanıcı isteği
        // üzerine bina artık FAKÜLTEDEN seçilir ("bina kaynağı fakülte olacak"): form FacultyId
        // gönderir, Building string'i RoomService'te bu fakültenin adından türetilir. Böylece
        // Building'e dayanan mevcut mantık (solver BUILDING_CHANGE, benzersizlik indeksi,
        // import/export) bozulmadan çalışmaya devam eder.
        // ZORUNLU: her derslik bir fakülteye (dolayısıyla bir üniversiteye) bağlı olmalı.
        [Required(ErrorMessage = "Fakülte seçimi zorunludur.")]
        public int? FacultyId { get; set; }
    }

    public static class RoomMapping
    {
        public static RoomDto ToDto(this Room entity)
        {
            return new RoomDto(
                entity.Id,
                entity.Code,
                entity.Name,
                entity.Capacity,
                entity.RoomType,
                entity.Building,
                entity.FacultyId
            );
        }

        public static void UpdateFromDto(this Room entity, RoomCreateDto dto)
        {
            entity.Code = dto.Code;
            entity.Name = dto.Name;
            entity.Capacity = dto.Capacity;
            entity.RoomType = dto.RoomType;
            entity.FacultyId = dto.FacultyId;
            // Benzersizlik indeksi (FacultyId, Building, RoomNumber). Building fakültenin
            // adından türetildiği için aynı fakültedeki tüm dersliklerde sabittir; bu yüzden
            // ayırt edici alan olarak RoomNumber = Code kullanılır (aksi halde aynı fakültede
            // ikinci derslik eklenemezdi). Building, RoomService'te set edilir.
            entity.RoomNumber = dto.Code;
        }
    }
}
