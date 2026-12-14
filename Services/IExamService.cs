using Entities;

namespace Services
{
    public interface IExamService
    {
        Task<IEnumerable<Exam>> GetAllAsync();
        Task<IEnumerable<Exam>> GetByOfferingAsync(int offeringId);
        Task<Exam?> GetByIdAsync(int id);
        Task<Exam> CreateAsync(Exam exam);
        Task<Exam> UpdateAsync(int id, Exam exam);
        Task DeleteAsync(int id);

        // ExamSession operations
        Task<ExamSession?> GetSessionByIdAsync(int sessionId);
        Task<ExamSession> CreateSessionAsync(ExamSession session);
        Task<ExamSession> UpdateSessionAsync(int sessionId, ExamSession session);
        Task DeleteSessionAsync(int sessionId);

        // ExamRoom operations
        Task<ExamRoom?> GetRoomByIdAsync(int examRoomId);
        Task<ExamRoom> AddRoomAsync(ExamRoom examRoom);
        Task DeleteRoomAsync(int examRoomId);

        // ExamProctor operations
        Task<ExamProctor> AssignProctorAsync(ExamProctor proctor);
        Task RemoveProctorAsync(int proctorId);
    }
}
