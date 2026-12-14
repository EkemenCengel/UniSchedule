using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    [Table("room_feature")]
    public class RoomFeature : BaseEntity
    {
        public int RoomId { get; set; }

        [Required]
        [MaxLength(100)]
        public string FeatureName { get; set; } = string.Empty;

        [ForeignKey(nameof(RoomId))]
        public virtual Room Room { get; set; } = null!;
    }
}
