using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    public class InstructorAvailability : BaseEntity
    {
        public int InstructorId { get; set; }
        public int TimeSlotId { get; set; }
        public int SemesterId { get; set; }

        public AvailabilityStatus Status { get; set; } = AvailabilityStatus.Available;

        [ForeignKey(nameof(InstructorId))]
        public virtual Instructor Instructor { get; set; } = null!;

        [ForeignKey(nameof(TimeSlotId))]
        public virtual TimeSlot TimeSlot { get; set; } = null!;

        [ForeignKey(nameof(SemesterId))]
        public virtual Semester Semester { get; set; } = null!;
    }
}
