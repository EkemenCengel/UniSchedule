using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    [Table("instructor_unavailability")]
    public class InstructorUnavailability : BaseEntity
    {
        public int InstructorId { get; set; }
        public int TermId { get; set; }
        public byte DayOfWeekNumber { get; set; }
        public int? TimeSlotId { get; set; }

        [MaxLength(255)]
        public string? Reason { get; set; }

        [ForeignKey(nameof(InstructorId))]
        public virtual Instructor Instructor { get; set; } = null!;

        [ForeignKey(nameof(TermId))]
        public virtual AcademicTerm Term { get; set; } = null!;

        [ForeignKey(nameof(TimeSlotId))]
        public virtual TimeSlot? TimeSlot { get; set; }
    }
}
