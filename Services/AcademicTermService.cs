using Entities;
using Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Services
{
    public class AcademicTermService : IAcademicTermService
    {
        private readonly IGenericRepository<AcademicTerm> _repository;

        public AcademicTermService(IGenericRepository<AcademicTerm> repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<AcademicTerm>> GetAllAsync()
        {
            return await _repository.Query()
                .Include(t => t.University)
                .OrderByDescending(t => t.StartDate)
                .ToListAsync();
        }

        public async Task<AcademicTerm?> GetActiveAsync()
        {
            return await _repository.Query()
                .Include(t => t.University)
                .FirstOrDefaultAsync(t => t.IsActive);
        }

        public async Task<AcademicTerm?> GetByIdAsync(int id)
        {
            return await _repository.Query()
                .Include(t => t.University)
                .Include(t => t.ScheduleScenarios)
                .FirstOrDefaultAsync(t => t.Id == id);
        }

        public async Task<AcademicTerm> CreateAsync(AcademicTerm term)
        {
            // Aynı anda yalnızca BİR dönem aktif olmalı: yeni dönem aktif geliyorsa
            // diğer tüm aktif dönemleri pasifleştir.
            if (term.IsActive)
            {
                await DeactivateOtherActiveTermsAsync(null);
            }
            return await _repository.AddAsync(term);
        }

        public async Task<AcademicTerm> UpdateAsync(int id, AcademicTerm term)
        {
            var existing = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"AcademicTerm with id {id} not found.");

            existing.Name = term.Name;
            existing.SemesterType = term.SemesterType;
            existing.StartDate = term.StartDate;
            existing.EndDate = term.EndDate;
            existing.IsActive = term.IsActive;

            // Bu dönem aktif ediliyorsa diğer tüm aktif dönemleri pasifleştir.
            if (existing.IsActive)
            {
                await DeactivateOtherActiveTermsAsync(existing.Id);
            }

            return await _repository.UpdateAsync(existing);
        }

        // "Aynı anda tek aktif dönem" değişmezini korur (sistem genelinde — dönem çözümü
        // ResolveTermIdAsync/GetActiveAsync üniversiteye göre değil GLOBAL ilk aktif dönemi seçer).
        // Yüklenen diğer dönemler aynı DbContext'te izlendiğinden, çağıran AddAsync/UpdateAsync
        // içindeki tek SaveChanges hepsini birlikte yazar.
        private async Task DeactivateOtherActiveTermsAsync(int? exceptId)
        {
            var query = _repository.Query().Where(t => t.IsActive);
            if (exceptId.HasValue)
            {
                query = query.Where(t => t.Id != exceptId.Value);
            }

            var others = await query.ToListAsync();
            foreach (var other in others)
            {
                other.IsActive = false;
            }
        }

        public async Task<AcademicTerm> CloneAsync(int sourceTermId, string newName)
        {
            var source = await _repository.GetByIdAsync(sourceTermId)
                ?? throw new KeyNotFoundException($"Source term with id {sourceTermId} not found.");

            var newTerm = new AcademicTerm
            {
                UniversityId = source.UniversityId,
                Name = newName,
                SemesterType = source.SemesterType,
                StartDate = source.StartDate,
                EndDate = source.EndDate,
                IsActive = false,
                ClonedFromTermId = sourceTermId
            };

            return await _repository.AddAsync(newTerm);
        }

        public async Task DeleteAsync(int id)
        {
            if (!await _repository.ExistsAsync(id))
                throw new KeyNotFoundException($"AcademicTerm with id {id} not found.");

            await _repository.DeleteAsync(id);
        }
    }
}
