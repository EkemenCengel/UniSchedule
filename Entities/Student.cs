using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    /// <summary>
    /// Sweep #12 — Öğrenci girişi için minimal kayıt.
    /// Şifresiz: kimlik StudentNumber + StudentGroup'tan türetilen DepartmentId/Year ile doğrulanır.
    /// Her öğrenci tam olarak bir StudentGroup'a bağlıdır (CENG3A, EE2B, vs.).
    /// </summary>
    public class Student : BaseEntity
    {
        [Required]
        [MaxLength(20)]
        public string StudentNumber { get; set; } = string.Empty;

        [Required]
        [MaxLength(150)]
        public string FullName { get; set; } = string.Empty;

        public int StudentGroupId { get; set; }

        [ForeignKey(nameof(StudentGroupId))]
        public virtual StudentGroup? StudentGroup { get; set; }
    }
}
