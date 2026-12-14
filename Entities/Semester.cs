using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    public class Semester : BaseEntity
    {
        [Range(2000, 2100)]
        public int Year { get; set; }

        public SemesterPeriod Period { get; set; }

        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public DateTime? StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        public int? UniversityId { get; set; }

        public int? ClonedFromTermId { get; set; }

        [ForeignKey(nameof(UniversityId))]
        public virtual University? University { get; set; }

        [ForeignKey(nameof(ClonedFromTermId))]
        public virtual Semester? ClonedFromTerm { get; set; }

        public virtual ICollection<Semester> Clones { get; set; } = new List<Semester>();
        public virtual ICollection<Offering> Offerings { get; set; } = new List<Offering>();
        public virtual ICollection<Schedule> Schedules { get; set; } = new List<Schedule>();
        public virtual ICollection<InstructorAvailability> InstructorAvailabilities { get; set; } = new List<InstructorAvailability>();
        public virtual ICollection<InstructorUnavailability> InstructorUnavailabilities { get; set; } = new List<InstructorUnavailability>();
        public virtual ICollection<InstructorPreference> InstructorPreferences { get; set; } = new List<InstructorPreference>();
        public virtual ICollection<TimeSlot> TimeSlots { get; set; } = new List<TimeSlot>();
        public virtual ConstraintSetting? ConstraintSetting { get; set; }
        public virtual ICollection<ConstraintInstance> ConstraintInstances { get; set; } = new List<ConstraintInstance>();
    }
}
