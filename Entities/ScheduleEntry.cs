using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    public class ScheduleEntry : BaseEntity
    {
        public int ScheduleId { get; set; }
        public int OfferingId { get; set; }
        public int RoomId { get; set; }
        public int TimeSlotId { get; set; }

        public int SessionNumber { get; set; }

        public bool IsManualEdit { get; set; }

        [NotMapped]
        public int ScenarioId
        {
            get => ScheduleId;
            set => ScheduleId = value;
        }

        [NotMapped]
        public int SessionIndex
        {
            get => SessionNumber;
            set => SessionNumber = value;
        }

        [NotMapped]
        public bool IsManualOverride
        {
            get => IsManualEdit;
            set => IsManualEdit = value;
        }

        [ForeignKey(nameof(ScheduleId))]
        public virtual Schedule Schedule { get; set; } = null!;

        [ForeignKey(nameof(OfferingId))]
        public virtual Offering Offering { get; set; } = null!;

        [ForeignKey(nameof(RoomId))]
        public virtual Room Room { get; set; } = null!;

        [ForeignKey(nameof(TimeSlotId))]
        public virtual TimeSlot TimeSlot { get; set; } = null!;
    }
}
