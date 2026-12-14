using Entities;

namespace Services
{
    public interface IAcademicTermService
    {
        Task<IEnumerable<AcademicTerm>> GetAllAsync();
        Task<AcademicTerm?> GetActiveAsync();
        Task<AcademicTerm?> GetByIdAsync(int id);
        Task<AcademicTerm> CreateAsync(AcademicTerm term);
        Task<AcademicTerm> UpdateAsync(int id, AcademicTerm term);
        Task<AcademicTerm> CloneAsync(int sourceTermId, string newName);
        Task DeleteAsync(int id);
    }
}
