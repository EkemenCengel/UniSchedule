using Entities;
using Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Services
{
    public class ScheduleScenarioService : IScheduleScenarioService
    {
        private readonly IGenericRepository<ScheduleScenario> _repository;

        public ScheduleScenarioService(IGenericRepository<ScheduleScenario> repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<ScheduleScenario>> GetAllAsync()
        {
            // Atama sayısı için Assignments (ders) + ExamSessions (sınav) yüklenir; aksi halde
            // sınav senaryolarında "0 atama" görünüyordu. (Kalite denetimi: SCEN-02)
            return await _repository.Query()
                .Include(ss => ss.Term)
                .Include(ss => ss.Assignments)
                .Include(ss => ss.ExamSessions)
                .OrderByDescending(ss => ss.CreatedAt)
                .ThenByDescending(ss => ss.Id)
                .ToListAsync();
        }

        public async Task<IEnumerable<ScheduleScenario>> GetByTermAsync(int termId)
        {
            return await _repository.Query()
                .Include(ss => ss.Term)
                .Include(ss => ss.Assignments)
                .Include(ss => ss.ExamSessions)
                .Where(ss => ss.TermId == termId)
                .OrderByDescending(ss => ss.CreatedAt)
                .ThenByDescending(ss => ss.Id)
                .ToListAsync();
        }

        public async Task<ScheduleScenario?> GetByIdAsync(int id)
        {
            return await _repository.Query()
                .Include(ss => ss.Term)
                .Include(ss => ss.Assignments)
                .FirstOrDefaultAsync(ss => ss.Id == id);
        }

        public async Task<ScheduleScenario> CreateAsync(ScheduleScenario scenario)
        {
            scenario.Status = ScheduleStatus.Draft;
            scenario.Locked = false;
            return await _repository.AddAsync(scenario);
        }

        public async Task<ScheduleScenario> UpdateAsync(int id, ScheduleScenario scenario)
        {
            var existing = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"{id} ID'li çizelge senaryosu bulunamadı.");

            if (existing.Locked)
                throw new InvalidOperationException("Kilitli bir senaryo güncellenemez.");

            existing.Name = scenario.Name;

            return await _repository.UpdateAsync(existing);
        }

        public async Task<ScheduleScenario> ApproveAsync(int id, string userId)
        {
            var existing = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"{id} ID'li çizelge senaryosu bulunamadı.");

            // Senaryolar çözücü tarafından Draft olarak üretilir (Completed durumuna geçiren bir akış
            // yoktur); bu yüzden Draft ve Completed senaryolar onaylanabilmeli. Aksi halde "Onayla"
            // butonu daima hata verirdi. Published/Archived/Rejected tekrar onaylanamaz. (Denetim: SCEN-01)
            if (existing.Status != ScheduleStatus.Draft && existing.Status != ScheduleStatus.Completed)
                throw new InvalidOperationException("Yalnızca taslak veya tamamlanmış senaryolar onaylanabilir.");

            existing.Status = ScheduleStatus.Published;
            existing.ApprovedAt = DateTime.UtcNow;
            existing.Locked = true;

            var updated = await _repository.UpdateAsync(existing);

            // Tek-aktif-yayın garantisi: aynı dönemde başka Published senaryo kalmasın.
            // (ScheduleService.ArchiveOtherPublishedSchedulesAsync muadili.)
            await ArchiveOtherPublishedInTermAsync(updated.Id, updated.TermId);

            return updated;
        }

        public async Task<ScheduleScenario> RejectAsync(int id, string userId)
        {
            var existing = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"{id} ID'li çizelge senaryosu bulunamadı.");

            existing.Status = ScheduleStatus.Rejected;
            existing.Locked = false;

            return await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            var existing = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"{id} ID'li çizelge senaryosu bulunamadı.");

            if (existing.Locked)
                throw new InvalidOperationException("Kilitli bir senaryo silinemez.");

            await _repository.DeleteAsync(id);
        }

        private async Task ArchiveOtherPublishedInTermAsync(int scenarioId, int termId)
        {
            var others = await _repository.Query()
                .Where(ss => ss.TermId == termId
                          && ss.Id != scenarioId
                          && ss.Status == ScheduleStatus.Published)
                .ToListAsync();

            foreach (var item in others)
            {
                item.Status = ScheduleStatus.Archived;
                await _repository.UpdateAsync(item);
            }
        }
    }
}
