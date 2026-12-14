using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    [Table("offering_group")]
    public class OfferingGroup : BaseEntity
    {
        public int OfferingId { get; set; }
        public int StudentGroupId { get; set; }

        [ForeignKey(nameof(OfferingId))]
        public virtual Offering Offering { get; set; } = null!;

        [ForeignKey(nameof(StudentGroupId))]
        public virtual StudentGroup StudentGroup { get; set; } = null!;
    }
}
