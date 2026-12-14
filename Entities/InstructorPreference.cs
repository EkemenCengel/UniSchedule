using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    [Table("instructor_preference")]
    public class InstructorPreference : BaseEntity
    {
        public int InstructorId { get; set; }
        public int TermId { get; set; }
        public byte DayOfWeekNumber { get; set; }
        public int? TimeSlotId { get; set; }
        public PreferenceType PreferenceType { get; set; } = PreferenceType.Preferred;
        public short Weight { get; set; } = 10;

        [ForeignKey(nameof(InstructorId))]
        public virtual Instructor Instructor { get; set; } = null!;

        [ForeignKey(nameof(TermId))]
        public virtual AcademicTerm Term { get; set; } = null!;

        [ForeignKey(nameof(TimeSlotId))]
        public virtual TimeSlot? TimeSlot { get; set; }
    }
}
