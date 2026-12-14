using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    [Table("offering_session")]
    public class OfferingSession : BaseEntity
    {
        public int OfferingId { get; set; }
        public byte SessionIndex { get; set; }
        public byte DurationHours { get; set; }
        public SessionType SessionType { get; set; } = SessionType.Theory;
        public RoomType? RequiredRoomType { get; set; }
        public bool SameDayRequired { get; set; }

        [ForeignKey(nameof(OfferingId))]
        public virtual Offering Offering { get; set; } = null!;
    }
}
