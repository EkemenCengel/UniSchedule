using Microsoft.EntityFrameworkCore;
using Entities;
using Repositories.Data;

namespace Repositories
{
    public class InstructorRepository : GenericRepository<Instructor>, IInstructorRepository
    {
        private readonly IGenericRepository<InstructorAvailability> _availabilityRepo;

        public InstructorRepository(AppDbContext context) : base(context)
        {
            _availabilityRepo = new GenericRepository<InstructorAvailability>(context);
        }

        public async Task<IEnumerable<Instructor>> GetAllWithDepartmentAsync()
        {
            return await _dbSet
                .Include(i => i.Department)
                .OrderBy(i => i.LastName)
                .ThenBy(i => i.FirstName)
                .ToListAsync();
        }

        public async Task<Instructor?> GetDetailAsync(int id)
        {
            return await _dbSet
                .Include(i => i.Department)
                .Include(i => i.Availabilities)
                    .ThenInclude(a => a.TimeSlot)
                .FirstOrDefaultAsync(i => i.Id == id);
        }

        public async Task<IEnumerable<InstructorAvailability>> GetAvailabilityAsync(int instructorId)
        {
            return await _availabilityRepo.Query()
                .Include(a => a.TimeSlot)
                .Include(a => a.Semester)
                .Where(a => a.InstructorId == instructorId)
                .ToListAsync();
        }

        public async Task ReplaceAvailabilityAsync(int instructorId, IEnumerable<InstructorAvailability> slots)
        {
            // BUG düzeltmesi 1: GenericRepository.DeleteAsync soft-delete yapıyor (IsDeleted=true).
            // instructor_availability_legacy üzerindeki unique index (InstructorId, TimeSlotId, SemesterId)
            // veritabanı seviyesinde olduğundan soft-deleted satırı görmez; ikinci kayıt denemesinde
            // "Duplicate entry '2-40-1'" hatasıyla 500 patlıyor.
            // Çözüm: hem aktif hem soft-deleted eski satırları fiziksel temizle + yenilerini tek
            // SaveChanges'te ekle.
            //
            // BUG düzeltmesi 2 (race condition): Aynı kullanıcı 2 sekmeden eş zamanlı save'lerse
            // T1.ToList() + T2.ToList() arası kesişimde aynı (instructor, slot, semester) için
            // double INSERT → DB unique violation. Çözüm: relational provider'da explicit
            // transaction + concurrency exception'ında 1 kere retry. InMemory test provider'da
            // transaction support yok, doğrudan execute edilir.
            const int maxAttempts = 2;
            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                var transaction = _context.Database.IsRelational()
                    ? await _context.Database.BeginTransactionAsync()
                    : null;
                try
                {
                    var dbSet = _context.Set<InstructorAvailability>();

                    var existing = await dbSet
                        .IgnoreQueryFilters()
                        .Where(a => a.InstructorId == instructorId)
                        .ToListAsync();

                    if (existing.Count > 0)
                    {
                        dbSet.RemoveRange(existing);
                    }

                    var slotList = slots.ToList();
                    if (slotList.Count > 0)
                    {
                        await dbSet.AddRangeAsync(slotList);
                    }

                    await _context.SaveChangesAsync();
                    if (transaction != null) await transaction.CommitAsync();
                    return;
                }
                catch (DbUpdateException ex) when (attempt < maxAttempts && IsUniqueViolation(ex))
                {
                    // Concurrent save kazanan diğer transaction'ı oldu — change tracker'ı temizle
                    // ve baştan başla. Bir kere retry; ikinci sefer de fail ederse hatayı throw et.
                    if (transaction != null) await transaction.RollbackAsync();
                    foreach (var entry in _context.ChangeTracker.Entries<InstructorAvailability>().ToList())
                    {
                        entry.State = EntityState.Detached;
                    }
                }
                finally
                {
                    if (transaction != null) await transaction.DisposeAsync();
                }
            }
        }

        private static bool IsUniqueViolation(DbUpdateException ex)
        {
            // MySqlConnector.MySqlException error number 1062 = ER_DUP_ENTRY
            // Burada provider-agnostic bir yaklaşım kullanıyoruz — inner exception message'a bakıyoruz.
            var msg = ex.InnerException?.Message ?? ex.Message;
            return msg.Contains("Duplicate entry", System.StringComparison.OrdinalIgnoreCase)
                || msg.Contains("UNIQUE constraint failed", System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
