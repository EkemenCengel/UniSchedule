using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    public class TimeSlot : BaseEntity
    {
        public DayOfWeek DayOfWeek { get; set; }

        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        [Range(1, 20)]
        public int SlotOrder { get; set; }

        public int? TermId { get; set; }

        public bool IsLunch { get; set; }

        [NotMapped]
        public int? SemesterId
        {
            get => TermId;
            set => TermId = value;
        }

        [ForeignKey(nameof(TermId))]
        public virtual AcademicTerm? Semester { get; set; }

        [NotMapped]
        public AcademicTerm? Term
        {
            get => Semester;
            set => Semester = value;
        }

        public virtual ICollection<InstructorAvailability> InstructorAvailabilities { get; set; } = new List<InstructorAvailability>();
        public virtual ICollection<ScheduleEntry> ScheduleEntries { get; set; } = new List<ScheduleEntry>();
        public virtual ICollection<InstructorUnavailability> InstructorUnavailabilities { get; set; } = new List<InstructorUnavailability>();
        public virtual ICollection<InstructorPreference> InstructorPreferences { get; set; } = new List<InstructorPreference>();
        public virtual ICollection<ScheduleAssignment> ScenarioAssignments { get; set; } = new List<ScheduleAssignment>();
        public virtual ICollection<ExamSession> ExamSessions { get; set; } = new List<ExamSession>();
    }
}
