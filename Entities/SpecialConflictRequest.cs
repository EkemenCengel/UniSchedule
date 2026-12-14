using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    public class SpecialConflictRequest : BaseEntity
    {
        public int SemesterId { get; set; }
        public int SourceOfferingId { get; set; }
        public int TargetOfferingId { get; set; }

        [MaxLength(500)]
        public string Description { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        [ForeignKey(nameof(SemesterId))]
        public virtual Semester Semester { get; set; } = null!;

        [ForeignKey(nameof(SourceOfferingId))]
        public virtual Offering SourceOffering { get; set; } = null!;

        [ForeignKey(nameof(TargetOfferingId))]
        public virtual Offering TargetOffering { get; set; } = null!;
    }
}
