using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    [Table("program")]
    public class AcademicProgram : BaseEntity
    {
        public int DepartmentId { get; set; }

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        public DegreeLevel DegreeLevel { get; set; } = DegreeLevel.Lisans;

        [ForeignKey(nameof(DepartmentId))]
        public virtual Department Department { get; set; } = null!;

        public virtual ICollection<Curriculum> Curricula { get; set; } = new List<Curriculum>();
    }
}
