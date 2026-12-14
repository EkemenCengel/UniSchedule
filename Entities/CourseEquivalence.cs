using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    [Table("course_equivalence")]
    public class CourseEquivalence : BaseEntity
    {
        public int CourseId1 { get; set; }
        public int CourseId2 { get; set; }
        public EquivalenceType EquivalenceType { get; set; } = EquivalenceType.Intibak;

        [ForeignKey(nameof(CourseId1))]
        public virtual Course Course1 { get; set; } = null!;

        [ForeignKey(nameof(CourseId2))]
        public virtual Course Course2 { get; set; } = null!;
    }
}
