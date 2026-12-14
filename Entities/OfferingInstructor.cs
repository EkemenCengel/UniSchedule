using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    [Table("offering_instructor")]
    public class OfferingInstructor : BaseEntity
    {
        public int OfferingId { get; set; }
        public int InstructorId { get; set; }
        public OfferingInstructorRole Role { get; set; } = OfferingInstructorRole.Primary;

        [ForeignKey(nameof(OfferingId))]
        public virtual Offering Offering { get; set; } = null!;

        [ForeignKey(nameof(InstructorId))]
        public virtual Instructor Instructor { get; set; } = null!;
    }
}
