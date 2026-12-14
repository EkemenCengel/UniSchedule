using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    [Table("curriculum")]
    public class Curriculum : BaseEntity
    {
        public int ProgramId { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public short StartYear { get; set; }

        public bool IsActive { get; set; } = true;

        [ForeignKey(nameof(ProgramId))]
        public virtual AcademicProgram Program { get; set; } = null!;

        public virtual ICollection<StudentGroup> StudentGroups { get; set; } = new List<StudentGroup>();
        public virtual ICollection<Course> Courses { get; set; } = new List<Course>();
    }
}
