using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    [Table("academic_term")]
    public class AcademicTerm : BaseEntity
    {
        public int UniversityId { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public SemesterPeriod SemesterType { get; set; } = SemesterPeriod.Guz;

        public DateOnly StartDate { get; set; }

        public DateOnly EndDate { get; set; }

        public bool IsActive { get; set; }

        public int? ClonedFromTermId { get; set; }

        [ForeignKey(nameof(UniversityId))]
        public virtual University University { get; set; } = null!;

        [ForeignKey(nameof(ClonedFromTermId))]
        public virtual AcademicTerm? ClonedFromTerm { get; set; }

        public virtual ICollection<AcademicTerm> Clones { get; set; } = new List<AcademicTerm>();
        public virtual ICollection<TimeSlot> TimeSlots { get; set; } = new List<TimeSlot>();
        public virtual ICollection<Offering> Offerings { get; set; } = new List<Offering>();
        public virtual ICollection<ConstraintInstance> ConstraintInstances { get; set; } = new List<ConstraintInstance>();
        public virtual ICollection<ScheduleScenario> ScheduleScenarios { get; set; } = new List<ScheduleScenario>();
        public virtual ICollection<InstructorUnavailability> InstructorUnavailabilities { get; set; } = new List<InstructorUnavailability>();
        public virtual ICollection<InstructorPreference> InstructorPreferences { get; set; } = new List<InstructorPreference>();
    }
}
