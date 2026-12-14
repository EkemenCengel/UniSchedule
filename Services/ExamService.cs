using Entities;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Services
{
    public class ExamService : IExamService
    {
        private readonly IGenericRepository<Exam> _examRepo;
        private readonly IGenericRepository<ExamSession> _sessionRepo;
        private readonly IGenericRepository<ExamRoom> _roomRepo;
        private readonly IGenericRepository<ExamProctor> _proctorRepo;

        public ExamService(
            IGenericRepository<Exam> examRepo,
            IGenericRepository<ExamSession> sessionRepo,
            IGenericRepository<ExamRoom> roomRepo,
            IGenericRepository<ExamProctor> proctorRepo)
        {
            _examRepo = examRepo;
            _sessionRepo = sessionRepo;
            _roomRepo = roomRepo;
            _proctorRepo = proctorRepo;
        }

        public async Task<IEnumerable<Exam>> GetAllAsync()
        {
            // BUG #3: Önceki include zinciri Room/Instructor/TimeSlot navigation'larını çekmediği için
            // /api/exams listesinde roomCode, instructorName, courseCode hep boş geliyordu.
            return await _examRepo.Query()
                .Include(e => e.Offering)
                    .ThenInclude(o => o.Course)
                .Include(e => e.Offering)
                    .ThenInclude(o => o.Instructor)
                .Include(e => e.Sessions)
                    .ThenInclude(s => s.TimeSlot)
                .Include(e => e.Sessions)
                    .ThenInclude(s => s.Rooms)
                        .ThenInclude(r => r.Room)
                .Include(e => e.Sessions)
                    .ThenInclude(s => s.Rooms)
                        .ThenInclude(r => r.Proctors)
                            .ThenInclude(p => p.Instructor)
                .OrderBy(e => e.Offering.Course.Code)
                .ThenBy(e => e.ExamType)
                .ToListAsync();
        }

        public async Task<IEnumerable<Exam>> GetByOfferingAsync(int offeringId)
        {
            return await _examRepo.Query()
                .Include(e => e.Offering)
                    .ThenInclude(o => o.Course)
                .Include(e => e.Offering)
                    .ThenInclude(o => o.Instructor)
                .Include(e => e.Sessions)
                    .ThenInclude(s => s.TimeSlot)
                .Include(e => e.Sessions)
                    .ThenInclude(s => s.Rooms)
                        .ThenInclude(r => r.Room)
                .Include(e => e.Sessions)
                    .ThenInclude(s => s.Rooms)
                        .ThenInclude(r => r.Proctors)
                            .ThenInclude(p => p.Instructor)
                .Where(e => e.OfferingId == offeringId)
                .ToListAsync();
        }

        public async Task<Exam?> GetByIdAsync(int id)
        {
            return await _examRepo.Query()
                .Include(e => e.Offering)
                    .ThenInclude(o => o.Course)
                .Include(e => e.Offering)
                    .ThenInclude(o => o.Instructor)
                .Include(e => e.Sessions)
                    .ThenInclude(s => s.TimeSlot)
                .Include(e => e.Sessions)
                    .ThenInclude(s => s.Rooms)
                        .ThenInclude(r => r.Room)
                .Include(e => e.Sessions)
                    .ThenInclude(s => s.Rooms)
                        .ThenInclude(r => r.Proctors)
                            .ThenInclude(p => p.Instructor)
                .FirstOrDefaultAsync(e => e.Id == id);
        }

        public async Task<Exam> CreateAsync(Exam exam)
        {
            // Önceki #5: Bir derse aynı sınav türünden (Vize/Final/Bütünleme) yalnızca bir
            // Exam kaydı olabilmeli. Aksi halde solver aynı offering için aynı sınav türünü
            // birden fazla kez planlamaya çalışır, ve UI'da "5 Final" gibi mantıksız liste çıkar.
            // DB-level unique index yok; service-layer kontrolüyle tutarlılığı sağlıyoruz.
            var dup = await _examRepo.Query()
                .AnyAsync(e => e.OfferingId == exam.OfferingId && e.ExamType == exam.ExamType);
            if (dup)
            {
                throw new InvalidOperationException(
                    $"Bu ders için '{exam.ExamType}' türünde bir sınav zaten mevcut.");
            }

            return await _examRepo.AddAsync(exam);
        }

        public async Task<Exam> UpdateAsync(int id, Exam exam)
        {
            var existing = await _examRepo.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"{id} ID'li sınav bulunamadı.");

            // ExamType değiştiriliyorsa aynı offering için yeni türde duplicate olmasın.
            if (existing.ExamType != exam.ExamType)
            {
                var dup = await _examRepo.Query()
                    .AnyAsync(e => e.Id != id
                                && e.OfferingId == existing.OfferingId
                                && e.ExamType == exam.ExamType);
                if (dup)
                {
                    throw new InvalidOperationException(
                        $"Bu ders için '{exam.ExamType}' türünde bir sınav zaten mevcut.");
                }
            }

            existing.ExamType = exam.ExamType;
            existing.DurationMinutes = exam.DurationMinutes;
            existing.RequiredSlots = exam.RequiredSlots;
            existing.SpecialRoomReq = exam.SpecialRoomReq;

            return await _examRepo.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            if (!await _examRepo.ExistsAsync(id))
                throw new KeyNotFoundException($"{id} ID'li sınav bulunamadı.");

            await _examRepo.DeleteAsync(id);
        }

        public async Task<ExamSession?> GetSessionByIdAsync(int sessionId)
        {
            return await _sessionRepo.Query()
                .Include(s => s.TimeSlot)
                .Include(s => s.Rooms)
                    .ThenInclude(r => r.Room)
                .Include(s => s.Rooms)
                    .ThenInclude(r => r.Proctors)
                        .ThenInclude(p => p.Instructor)
                .FirstOrDefaultAsync(s => s.Id == sessionId);
        }

        public async Task<ExamSession> CreateSessionAsync(ExamSession session)
        {
            return await _sessionRepo.AddAsync(session);
        }

        public async Task<ExamSession> UpdateSessionAsync(int sessionId, ExamSession session)
        {
            var existing = await _sessionRepo.GetByIdAsync(sessionId)
                ?? throw new KeyNotFoundException($"{sessionId} ID'li sınav oturumu bulunamadı.");

            existing.ExamDate = session.ExamDate;
            existing.TimeSlotId = session.TimeSlotId;

            return await _sessionRepo.UpdateAsync(existing);
        }

        public async Task DeleteSessionAsync(int sessionId)
        {
            if (!await _sessionRepo.ExistsAsync(sessionId))
                throw new KeyNotFoundException($"{sessionId} ID'li sınav oturumu bulunamadı.");

            await _sessionRepo.DeleteAsync(sessionId);
        }

        public async Task<ExamRoom?> GetRoomByIdAsync(int examRoomId)
        {
            return await _roomRepo.Query()
                .Include(r => r.Room)
                .Include(r => r.Proctors)
                .FirstOrDefaultAsync(r => r.Id == examRoomId);
        }

        public async Task<ExamRoom> AddRoomAsync(ExamRoom examRoom)
        {
            // BUG #2 tamamlayıcısı: Aynı (ExamSessionId, RoomId) çifti birden fazla satır olamaz.
            // Aksi halde tek sınav oturumuna aynı oda iki kez eklenip seat allocation çift sayılıyor.
            var dup = await _roomRepo.Query()
                .AnyAsync(r => r.ExamSessionId == examRoom.ExamSessionId
                            && r.RoomId == examRoom.RoomId);
            if (dup)
            {
                throw new InvalidOperationException(
                    "Bu salon, bu sınav oturumuna zaten atanmış.");
            }

            return await _roomRepo.AddAsync(examRoom);
        }

        public async Task DeleteRoomAsync(int examRoomId)
        {
            if (!await _roomRepo.ExistsAsync(examRoomId))
                throw new KeyNotFoundException($"{examRoomId} ID'li sınav salonu bulunamadı.");

            await _roomRepo.DeleteAsync(examRoomId);
        }

        public async Task<ExamProctor> AssignProctorAsync(ExamProctor proctor)
        {
            // Hedef odanın ait olduğu oturumun (tarih, slot) bilgisini almamız lazım,
            // çünkü çakışma kontrolü sınav-saati bazında yapılır.
            var targetRoom = await _roomRepo.Query()
                .Include(r => r.ExamSession)
                .FirstOrDefaultAsync(r => r.Id == proctor.ExamRoomId)
                ?? throw new KeyNotFoundException($"{proctor.ExamRoomId} ID'li sınav salonu bulunamadı.");

            var examDate = targetRoom.ExamSession.ExamDate;
            var timeSlotId = targetRoom.ExamSession.TimeSlotId;

            // BUG #1: Aynı (oda, eğitmen) çifti için ikinci satır olamaz.
            // Aksi halde tek sınavda aynı kişi hem başgözetmen hem normal gözetmen
            // olarak iki kez yazılabiliyordu.
            var sameRoomDup = await _proctorRepo.Query()
                .AnyAsync(p => p.ExamRoomId == proctor.ExamRoomId
                            && p.InstructorId == proctor.InstructorId);
            if (sameRoomDup)
            {
                throw new InvalidOperationException(
                    "Bu öğretim elemanı bu salona zaten gözetmen olarak atanmış.");
            }

            // BUG #2: Aynı eğitmen aynı (tarih, slot)'ta başka bir odada gözetmense reddet.
            // Tek bir kişi aynı saatte iki ayrı salonda gözetmenlik yapamaz.
            var crossSlotConflict = await _proctorRepo.Query()
                .Include(p => p.ExamRoom)
                    .ThenInclude(r => r.ExamSession)
                .AnyAsync(p => p.InstructorId == proctor.InstructorId
                            && p.ExamRoom.ExamSession.ExamDate == examDate
                            && p.ExamRoom.ExamSession.TimeSlotId == timeSlotId);
            if (crossSlotConflict)
            {
                throw new InvalidOperationException(
                    $"Bu öğretim elemanı {examDate:dd.MM.yyyy} tarihinde aynı saatte başka bir salonda zaten gözetmen.");
            }

            return await _proctorRepo.AddAsync(proctor);
        }

        public async Task RemoveProctorAsync(int proctorId)
        {
            if (!await _proctorRepo.ExistsAsync(proctorId))
                throw new KeyNotFoundException($"{proctorId} ID'li gözetmen ataması bulunamadı.");

            await _proctorRepo.DeleteAsync(proctorId);
        }
    }
}
