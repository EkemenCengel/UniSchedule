using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    public class StudentGroup : BaseEntity
    {
        [MaxLength(20)]
        public string Code { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Range(1, 8)]
        public int Year { get; set; }

        [Range(1, 8)]
        public int YearLevel
        {
            get => Year;
            set => Year = value;
        }

        [Range(1, 500)]
        public int StudentCount { get; set; }

        public int DepartmentId { get; set; }

        public int? CurriculumId { get; set; }

        [MaxLength(10)]
        public string? Section { get; set; }

        [ForeignKey(nameof(DepartmentId))]
        public virtual Department? Department { get; set; }

        [ForeignKey(nameof(CurriculumId))]
        public virtual Curriculum? Curriculum { get; set; }

        public virtual ICollection<Offering> Offerings { get; set; } = new List<Offering>();
        public virtual ICollection<OfferingGroup> OfferingGroups { get; set; } = new List<OfferingGroup>();
    }
}
