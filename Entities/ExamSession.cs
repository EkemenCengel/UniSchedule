using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    [Table("exam_session")]
    public class ExamSession : BaseEntity
    {
        public int ExamId { get; set; }

        // Sweep #16: Manuel sınav oturumları için nullable. Solver tarafından yaratılan
        // session'lar bir scenario'ya bağlı; ExamDetailModal'dan eklenen manuel session'lar
        // scenario'suz olabilir (kullanıcı solver çağırmadan önce sınav planı yapabilir).
        public int? ScenarioId { get; set; }
        public DateOnly ExamDate { get; set; }
        public int TimeSlotId { get; set; }

        [ForeignKey(nameof(ExamId))]
        public virtual Exam Exam { get; set; } = null!;

        [ForeignKey(nameof(ScenarioId))]
        public virtual ScheduleScenario? Scenario { get; set; }

        [ForeignKey(nameof(TimeSlotId))]
        public virtual TimeSlot TimeSlot { get; set; } = null!;

        public virtual ICollection<ExamRoom> Rooms { get; set; } = new List<ExamRoom>();
    }
}
