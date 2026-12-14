using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    [Table("exam")]
    public class Exam : BaseEntity
    {
        public int OfferingId { get; set; }
        public ExamType ExamType { get; set; } = ExamType.Vize;
        public short DurationMinutes { get; set; }
        public byte RequiredSlots { get; set; } = 1;
        public bool SpecialRoomReq { get; set; }

        [ForeignKey(nameof(OfferingId))]
        public virtual Offering Offering { get; set; } = null!;

        public virtual ICollection<ExamSession> Sessions { get; set; } = new List<ExamSession>();
    }
}
