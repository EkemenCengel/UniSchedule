using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    [Table("exam_room")]
    public class ExamRoom : BaseEntity
    {
        public int ExamSessionId { get; set; }
        public int RoomId { get; set; }
        public short AllocatedStudents { get; set; }

        [ForeignKey(nameof(ExamSessionId))]
        public virtual ExamSession ExamSession { get; set; } = null!;

        [ForeignKey(nameof(RoomId))]
        public virtual Room Room { get; set; } = null!;

        public virtual ICollection<ExamProctor> Proctors { get; set; } = new List<ExamProctor>();
    }
}
