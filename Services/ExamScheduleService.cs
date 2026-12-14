using ClosedXML.Excel;
using Entities;
using Entities.Enums;
using Google.OrTools.Sat;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Repositories.Data;
using Services.Models;

namespace Services
{
    public class ExamScheduleService : IExamScheduleService
    {
        private readonly AppDbContext _context;
        private readonly IActivityLogService _activityLogService;

        public ExamScheduleService(AppDbContext context, IActivityLogService activityLogService)
        {
            _context = context;
            _activityLogService = activityLogService;
        }

        public async Task<ExamPreflightResultModel> PreflightAsync(int? semesterId, int? actorDepartmentId = null, IEnumerable<int>? offeringIds = null, string? examType = null, CancellationToken cancellationToken = default)
        {
            var semester = await ResolveSemesterAsync(semesterId, cancellationToken);
            var result = new ExamPreflightResultModel();

            // Sweep #19: bölüm-bazlı kapsam. Mehmet (CENG) preflight çağırırsa EE sınavları
            // listede görünmez; uyarılar da yalnızca kendi bölümünün sınavlarını kapsar.
            // offeringIds verildiyse aynı zamanda offering-subset uygulanır (subset yalnız daraltır).
            // persistNewExams: false → preflight salt-okunur; otomatik sınavlar yalnızca solve'da yazılır.
            // Ama seçili dersler için (subset) sanal birimler üretilir ki kapasite kontrolü
            // "dahil edilecek tüm dersler" üzerinden yapılsın.
            var (units, _) = await BuildExamUnitsAsync(semester.Id, cancellationToken, actorDepartmentId, offeringIds, persistNewExams: false, examTypeFilter: ParseExamType(examType));
            if (units.Count == 0)
            {
                result.Issues.Add(new PreflightIssueModel { Code = "no-exams", Message = "Seçili dönem için tanımlı sınav yok." });
                return result;
            }

            var rooms = await _context.Rooms.Where(r => r.CapacityExam > 0).ToListAsync(cancellationToken);
            if (rooms.Count == 0)
            {
                result.Issues.Add(new PreflightIssueModel { Code = "no-rooms", Message = "Sınav kapasitesi tanımlı salon yok." });
            }

            var timeSlots = await _context.TimeSlots.OrderBy(t => t.DayOfWeek).ThenBy(t => t.SlotOrder).ToListAsync(cancellationToken);
            if (timeSlots.Count == 0)
            {
                result.Issues.Add(new PreflightIssueModel { Code = "no-time-slots", Message = "En az bir zaman dilimi tanımlı olmalıdır." });
            }

            var totalCapacity = rooms.Sum(r => r.CapacityExam);
            foreach (var unit in units)
            {
                if (unit.StudentCount > totalCapacity)
                {
                    result.Issues.Add(new PreflightIssueModel
                    {
                        Code = "insufficient-capacity",
                        Message = $"{unit.CourseCode} sınavı için {unit.StudentCount} kişilik alan gerekli, ancak toplam kapasite sadece {totalCapacity}.",
                        OfferingId = unit.RepresentativeExam.OfferingId
                    });
                }
            }

            return result;
        }

        public async Task<ExamSolveSummaryModel> SolveAsync(ExamSolveRequestModel request, string? actorUserId, int? actorDepartmentId, CancellationToken cancellationToken = default)
        {
            var semester = await ResolveSemesterAsync(request.SemesterId, cancellationToken);

            // IDEMPOTENCY: Aynı user aynı semester için son 30s içinde scenario yarattıysa
            // OR-Tools'u yeniden çalıştırmak yerine onu yeniden döndür. Üst üste tıklama,
            // network gecikmesi nedeniyle gelen ardışık istekler duplicate scenario yaratmaz.
            if (!string.IsNullOrEmpty(actorUserId))
            {
                var threshold = DateTime.UtcNow.AddSeconds(-30);
                var recent = await _context.ScheduleScenarios
                    .Where(s => s.TermId == semester.Id
                             && s.CreatedByUserId == actorUserId
                             && s.CreatedAt > threshold)
                    .OrderByDescending(s => s.CreatedAt)
                    .FirstOrDefaultAsync(cancellationToken);
                if (recent != null)
                {
                    var sessionCount = await _context.ExamSessions.CountAsync(es => es.ScenarioId == recent.Id, cancellationToken);
                    var roomCount = await _context.ExamRooms.CountAsync(er => er.ExamSession.ScenarioId == recent.Id, cancellationToken);
                    return new ExamSolveSummaryModel
                    {
                        ScenarioId = recent.Id,
                        Name = recent.Name,
                        SemesterId = semester.Id,
                        TotalExams = sessionCount,
                        AssignedExams = sessionCount,
                        TotalRoomAllocations = roomCount,
                        SolveDuration = 0, // cached
                        IsFeasible = recent.HardViolations == 0,
                        Messages = new[] { "Idempotent: recent scenario reused." }
                    };
                }
            }

            // Offering-subset: request.OfferingIds null/boş ise eski davranış (dönemin tüm sınavları),
            // dolu ise yalnızca seçilen offering'lerin sınavları. Subset preflight'a da uygulanır ki
            // kapasite/oda kontrolü daraltılmış kümeyle yapılsın.
            var preflight = await PreflightAsync(semester.Id, actorDepartmentId, request.OfferingIds, request.ExamType, cancellationToken);
            if (!preflight.CanSolve)
            {
                throw new InvalidOperationException(string.Join(" ", preflight.Issues.Select(i => i.Message)));
            }

            // Sweep #19: bölüm-bazlı kapsam. Mehmet solve çağırırsa scenario yalnızca CENG
            // sınavlarını içerir; EE Hoca'ya yanlışlıkla başgözetmenlik atanması artık olamaz.
            // offeringIds ile küme ayrıca daraltılır; her offering için Exam otomatik yaratma
            // (assignment döngüsü) mantığı aynen kalır, yalnız offering kümesi daralır.
            // persistNewExams: true → sınavı tanımlı olmayan seçili dersler için varsayılan sınav
            // yaratılıp DB'ye yazılır (solve öncesi). Böylece TÜM seçili dersler programa girer.
            var (units, createdExamIds) = await BuildExamUnitsAsync(semester.Id, cancellationToken, actorDepartmentId, request.OfferingIds, persistNewExams: true, examTypeFilter: ParseExamType(request.ExamType));
            var rooms = await _context.Rooms.Where(r => r.CapacityExam > 0).OrderByDescending(r => r.CapacityExam).ToListAsync(cancellationToken);
            var timeSlots = await _context.TimeSlots.OrderBy(t => t.DayOfWeek).ThenBy(t => t.SlotOrder).ToListAsync(cancellationToken);

            var examDates = BuildExamDates(request.StartDate, request.EndDate);
            if (examDates.Count == 0)
            {
                throw new InvalidOperationException("Belirtilen tarih aralığında uygun sınav günü yok.");
            }

            var timeSlotsPerDay = timeSlots
                .GroupBy(t => t.DayOfWeek)
                .ToDictionary(g => g.Key, g => g.OrderBy(t => t.SlotOrder).ToList());

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var solution = TrySolveExamsWithOrTools(units, rooms, examDates, timeSlotsPerDay, request.MinGapDays, request.SolveTimeoutSeconds);
            if (!solution.IsFeasible)
            {
                solution = TrySolveExamsGreedy(units, rooms, examDates, timeSlotsPerDay, request.MinGapDays);
            }
            stopwatch.Stop();

            if (!solution.IsFeasible)
            {
                // Çözüm yoksa bu çağrıda otomatik oluşturulan (oturumsuz) sınavları geri al → yetim kayıt kalmasın.
                if (createdExamIds.Count > 0)
                {
                    var orphans = await _context.Exams.Where(e => createdExamIds.Contains(e.Id)).ToListAsync(cancellationToken);
                    _context.Exams.RemoveRange(orphans);
                    await _context.SaveChangesAsync(cancellationToken);
                }
                throw new InvalidOperationException(string.Join(" ", solution.Messages));
            }

            // TXN-EXAM: scenario + tüm exam session + oda tahsisleri + activity-log tek atomik birim.
            // Döngü ortasında hata/iptal olursa session'lı ama room'suz/eksik senaryo kalmasın.
            // InMemory test provider transaction desteklemediğinden InstructorRepository.cs:60 desenini
            // izleyerek IsRelational() guard kullanılır (transaction==null → mevcut davranış korunur).
            var transaction = _context.Database.IsRelational()
                ? await _context.Database.BeginTransactionAsync(cancellationToken)
                : null;
            var totalRoomAllocations = 0;
            try
            {
                // Create scenario
                var scenario = new ScheduleScenario
                {
                    TermId = semester.Id,
                    Name = string.IsNullOrWhiteSpace(request.Name)
                        ? $"Sınav Programı {DateTime.UtcNow:yyyy-MM-dd HH:mm}"
                        : request.Name.Trim(),
                    Status = ScheduleStatus.Draft,
                    TotalPenalty = solution.TotalPenalty,
                    HardViolations = 0,
                    CreatedByUserId = actorUserId  // Idempotency lookup için
                };
                _context.ScheduleScenarios.Add(scenario);
                await _context.SaveChangesAsync(cancellationToken);

                // Save exam sessions and room allocations
                foreach (var assignment in solution.Assignments)
                {
                    var session = new ExamSession
                    {
                        ExamId = assignment.Unit.RepresentativeExam.Id,
                        ScenarioId = scenario.Id,
                        ExamDate = assignment.Date,
                        TimeSlotId = assignment.TimeSlot.Id
                    };
                    _context.ExamSessions.Add(session);
                    await _context.SaveChangesAsync(cancellationToken);

                    foreach (var roomAlloc in assignment.RoomAllocations)
                    {
                        _context.ExamRooms.Add(new ExamRoom
                        {
                            ExamSessionId = session.Id,
                            RoomId = roomAlloc.Room.Id,
                            AllocatedStudents = roomAlloc.StudentCount
                        });
                        totalRoomAllocations++;
                    }
                    await _context.SaveChangesAsync(cancellationToken);
                }

                await _activityLogService.LogAsync(
                    "exam-schedule-solved",
                    "ExamSchedule",
                    $"Exam schedule scenario #{scenario.Id} generated for semester {semester.Name}.",
                    actorUserId,
                    actorDepartmentId);

                if (transaction != null) await transaction.CommitAsync(cancellationToken);

                return new ExamSolveSummaryModel
                {
                    ScenarioId = scenario.Id,
                    Name = scenario.Name,
                    SemesterId = semester.Id,
                    TotalExams = units.Count,
                    AssignedExams = solution.Assignments.Count,
                    TotalRoomAllocations = totalRoomAllocations,
                    SolveDuration = stopwatch.Elapsed.TotalSeconds,
                    IsFeasible = true,
                    Messages = solution.Messages
                };
            }
            catch
            {
                if (transaction != null) await transaction.RollbackAsync(cancellationToken);
                throw;
            }
            finally
            {
                if (transaction != null) await transaction.DisposeAsync();
            }
        }

        // Kayıtlı sınav senaryolarını (isim/tarih/durum/sınav sayısı) listeler → kullanıcı isminden seçebilsin.
        public async Task<IReadOnlyCollection<ExamScenarioListItemModel>> ListScenariosAsync(int? semesterId, CancellationToken cancellationToken = default)
        {
            var query = _context.ScheduleScenarios.AsQueryable();
            if (semesterId.HasValue)
            {
                query = query.Where(s => s.TermId == semesterId.Value);
            }
            // ExamCount: s.ExamSessions navigation'ı yanlış FK kullandığından (EF konvansiyonu
            // ScenarioId yerine ScheduleScenarioId bekliyor) 0 dönüyordu. SolveAsync ile AYNI güvenilir
            // desen: ScenarioId üzerinden açık alt-sorgu. Enum.ToString() SQL'e çevrilemeyebilir →
            // önce çek, dönüşümü bellekte yap.
            var rows = await query
                .OrderByDescending(s => s.CreatedAt)
                .ThenByDescending(s => s.Id)
                .Select(s => new
                {
                    s.Id,
                    s.Name,
                    s.Status,
                    s.CreatedAt,
                    ExamCount = _context.ExamSessions.Count(es => es.ScenarioId == s.Id),
                    s.HardViolations
                })
                .ToListAsync(cancellationToken);

            return rows.Select(s => new ExamScenarioListItemModel
            {
                ScenarioId = s.Id,
                Name = s.Name,
                Status = s.Status.ToString().ToLowerInvariant(),
                CreatedAt = s.CreatedAt,
                ExamCount = s.ExamCount,
                IsFeasible = (s.HardViolations ?? 0) == 0
            }).ToList();
        }

        public async Task<ExamScheduleViewModel> GetByGroupAsync(int groupId, int scenarioId, CancellationToken cancellationToken = default)
        {
            // "Ders başına tek sınav" birleştirmesinde oturum tek bir TEMSİLCİ offering'e bağlıdır.
            // Grup görünümünü temsilci yerine DERS ÜYELİĞİ üzerinden eşle: bu dersin senaryonun
            // dönemine ait bu gruba açık bir offering'i varsa sınav görünür → dersin tüm şubelerinin
            // grupları sınavı görür (merge öncesi görünürlük korunur).
            var courseIds = await CoursesOfferedToGroupAsync(scenarioId, groupId, cancellationToken);
            return await BuildExamViewAsync(scenarioId, "group", groupId,
                s => courseIds.Contains(s.Exam.Offering.CourseId), cancellationToken);
        }

        public async Task<ExamScheduleViewModel> GetByInstructorAsync(int instructorId, int scenarioId, CancellationToken cancellationToken = default)
        {
            // Bkz. GetByGroupAsync: birleştirilmiş sınavı temsilci yerine DERS ÜYELİĞİ ile eşle, böylece
            // dersin farklı şubelerini veren tüm eğitmenler sınavı kendi görünümünde görür.
            var courseIds = await CoursesTaughtByInstructorAsync(scenarioId, instructorId, cancellationToken);
            return await BuildExamViewAsync(scenarioId, "instructor", instructorId,
                s => courseIds.Contains(s.Exam.Offering.CourseId), cancellationToken);
        }

        // Senaryonun dönemine ait, verilen GRUBA açık derslerin (CourseId) kümesi.
        // Birleştirilmiş sınav görünürlüğünü ders üyeliğiyle yeniden kurmak için kullanılır.
        private async Task<HashSet<int>> CoursesOfferedToGroupAsync(int scenarioId, int groupId, CancellationToken ct)
        {
            var termId = await _context.ScheduleScenarios
                .Where(s => s.Id == scenarioId).Select(s => (int?)s.TermId).FirstOrDefaultAsync(ct);
            if (termId == null) return new HashSet<int>();
            var ids = await _context.Offerings
                .Where(o => o.TermId == termId.Value && o.StudentGroupId == groupId)
                .Select(o => o.CourseId).Distinct().ToListAsync(ct);
            return ids.ToHashSet();
        }

        // Senaryonun dönemine ait, verilen EĞİTMENİN verdiği derslerin (CourseId) kümesi.
        private async Task<HashSet<int>> CoursesTaughtByInstructorAsync(int scenarioId, int instructorId, CancellationToken ct)
        {
            var termId = await _context.ScheduleScenarios
                .Where(s => s.Id == scenarioId).Select(s => (int?)s.TermId).FirstOrDefaultAsync(ct);
            if (termId == null) return new HashSet<int>();
            var ids = await _context.Offerings
                .Where(o => o.TermId == termId.Value && o.InstructorId == instructorId)
                .Select(o => o.CourseId).Distinct().ToListAsync(ct);
            return ids.ToHashSet();
        }

        public async Task<ExamScheduleViewModel> GetByRoomAsync(int roomId, int scenarioId, CancellationToken cancellationToken = default)
        {
            return await BuildExamViewAsync(scenarioId, "room", roomId,
                s => s.Rooms.Any(r => r.RoomId == roomId), cancellationToken);
        }

        // Filtresiz genel görünüm: senaryonun TÜM sınavları (bölümün toplu sınav programı).
        // Kullanıcı grup/hoca/derslik seçmeden tüm programı görür.
        public async Task<ExamScheduleViewModel> GetFullAsync(int scenarioId, CancellationToken cancellationToken = default)
        {
            return await BuildExamViewAsync(scenarioId, "all", 0, _ => true, cancellationToken);
        }

        // Bölüm bazlı görünüm: bir bölümün TÜM sınavları (dersin sahibi bölüme göre).
        public async Task<ExamScheduleViewModel> GetByDepartmentAsync(int departmentId, int scenarioId, CancellationToken cancellationToken = default)
        {
            return await BuildExamViewAsync(scenarioId, "department", departmentId,
                s => s.Exam.Offering.Course.DepartmentId == departmentId, cancellationToken);
        }

        // Sınav oturumunu yeni tarih+zaman dilimine taşır (manuel yer değiştirme).
        // Çakışma kontrolleri: aynı grubun aynı günde başka sınavı (EXAM_PER_DAY) + derslik doluluğu.
        public async Task MoveSessionAsync(ExamMoveRequestModel request, string? actorUserId, int? actorDepartmentId, CancellationToken cancellationToken = default)
        {
            var session = await _context.ExamSessions
                .Include(s => s.Exam).ThenInclude(e => e.Offering)
                .Include(s => s.Rooms)
                .FirstOrDefaultAsync(s => s.Id == request.ExamSessionId, cancellationToken)
                ?? throw new KeyNotFoundException("Sınav oturumu bulunamadı.");

            _ = await _context.TimeSlots.FirstOrDefaultAsync(t => t.Id == request.NewTimeSlotId, cancellationToken)
                ?? throw new KeyNotFoundException("Zaman dilimi bulunamadı.");

            var groupId = session.Exam.Offering.StudentGroupId;
            var groupClash = await _context.ExamSessions.AnyAsync(s =>
                s.ScenarioId == session.ScenarioId && s.Id != session.Id &&
                s.ExamDate == request.NewDate && s.Exam.Offering.StudentGroupId == groupId, cancellationToken);
            if (groupClash)
                throw new InvalidOperationException("Bu öğrenci grubunun seçilen günde zaten bir sınavı var.");

            var roomIds = session.Rooms.Select(r => r.RoomId).ToList();
            if (roomIds.Count > 0)
            {
                var roomClash = await _context.ExamSessions.AnyAsync(s =>
                    s.ScenarioId == session.ScenarioId && s.Id != session.Id &&
                    s.ExamDate == request.NewDate && s.TimeSlotId == request.NewTimeSlotId &&
                    s.Rooms.Any(r => roomIds.Contains(r.RoomId)), cancellationToken);
                if (roomClash)
                    throw new InvalidOperationException("Seçilen derslik(ler) o tarih ve saatte dolu.");
            }

            session.ExamDate = request.NewDate;
            session.TimeSlotId = request.NewTimeSlotId;
            await _context.SaveChangesAsync(cancellationToken);
            await _activityLogService.LogAsync("exam-session-moved", "ExamSession",
                $"Exam session #{session.Id} moved to {request.NewDate} slot {request.NewTimeSlotId}.", actorUserId, actorDepartmentId);
        }

        // Dışa aktarım için görünümü viewType/filterId'den çözer (boş/all → tüm senaryo).
        private async Task<ExamScheduleViewModel> ResolveExamViewAsync(int scenarioId, string? viewType, int? filterId, CancellationToken ct)
        {
            if (filterId.HasValue && filterId.Value > 0)
            {
                return (viewType?.ToLowerInvariant()) switch
                {
                    "department" => await GetByDepartmentAsync(filterId.Value, scenarioId, ct),
                    "group" => await GetByGroupAsync(filterId.Value, scenarioId, ct),
                    "room" => await GetByRoomAsync(filterId.Value, scenarioId, ct),
                    "instructor" => await GetByInstructorAsync(filterId.Value, scenarioId, ct),
                    _ => await GetFullAsync(scenarioId, ct),
                };
            }
            return await GetFullAsync(scenarioId, ct);
        }

        public async Task<byte[]> ExportExcelAsync(int scenarioId, string? viewType, int? filterId, CancellationToken cancellationToken = default)
        {
            var view = await ResolveExamViewAsync(scenarioId, viewType, filterId, cancellationToken);
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Sinav Programi");
            var headers = new[] { "Tarih", "Gün", "Başlangıç", "Bitiş", "Ders Kodu", "Ders Adı", "Sınav Türü", "Öğretim Elemanı", "Grup", "Derslikler", "Gözetmenler", "Süre (dk)" };
            for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];

            var row = 2;
            foreach (var it in view.Items.OrderBy(i => i.ExamDate).ThenBy(i => i.StartTime))
            {
                var rooms = string.Join(", ", it.Rooms.Select(r => r.RoomCode));
                var proctors = string.Join(", ", it.Rooms.SelectMany(r => r.Proctors).Select(p => $"{p.InstructorName}{(p.Role == "Basgozetmen" ? " (B)" : string.Empty)}"));
                sheet.Cell(row, 1).Value = it.ExamDate.ToString("yyyy-MM-dd");
                sheet.Cell(row, 2).Value = it.DayOfWeek.ToString();
                sheet.Cell(row, 3).Value = it.StartTime.ToString(@"hh\:mm");
                sheet.Cell(row, 4).Value = it.EndTime.ToString(@"hh\:mm");
                sheet.Cell(row, 5).Value = it.CourseCode;
                sheet.Cell(row, 6).Value = it.CourseName;
                sheet.Cell(row, 7).Value = it.ExamType;
                sheet.Cell(row, 8).Value = it.InstructorName;
                sheet.Cell(row, 9).Value = it.StudentGroupCode;
                sheet.Cell(row, 10).Value = rooms;
                sheet.Cell(row, 11).Value = proctors;
                sheet.Cell(row, 12).Value = it.DurationMinutes;
                row++;
            }
            sheet.Columns().AdjustToContents();
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        public async Task<byte[]> ExportPdfAsync(int scenarioId, string? viewType, int? filterId, CancellationToken cancellationToken = default)
        {
            var view = await ResolveExamViewAsync(scenarioId, viewType, filterId, cancellationToken);
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(24);
                    page.Size(PageSizes.A4.Landscape());
                    page.Header().Text($"Sınav Programı - Senaryo #{view.ScenarioId}").FontSize(18).Bold();
                    page.Content().Column(column =>
                    {
                        column.Spacing(6);
                        foreach (var it in view.Items.OrderBy(i => i.ExamDate).ThenBy(i => i.StartTime))
                        {
                            var rooms = string.Join(", ", it.Rooms.Select(r => r.RoomCode));
                            column.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingBottom(4).Text(
                                $"{it.ExamDate:yyyy-MM-dd} {it.StartTime:hh\\:mm}-{it.EndTime:hh\\:mm} | {it.CourseCode} {it.CourseName} | {it.ExamType} | {it.InstructorName} | {it.StudentGroupCode} | {rooms} | {it.DurationMinutes} dk");
                        }
                    });
                });
            });
            return document.GeneratePdf();
        }

        public async Task<ProctorAssignmentResultModel> AutoAssignProctorsAsync(int scenarioId, string? actorUserId, int? actorDepartmentId, CancellationToken cancellationToken = default)
        {
            var scenario = await _context.ScheduleScenarios.FirstOrDefaultAsync(s => s.Id == scenarioId, cancellationToken)
                ?? throw new KeyNotFoundException("Sınav çizelgesi senaryosu bulunamadı.");

            // IDEMPOTENCY: ActivityLog üzerinden son 30s içinde aynı scenarioId için aynı user
            // tarafından auto-assign çalıştırılmış mı bak. Çalışmışsa gerçek DB değişikliği
            // yapma — mevcut proctor sayılarını döndür. Algoritma deterministik olduğu için
            // sonuç zaten aynı olurdu; sadece gereksiz Delete+Insert işini engelliyoruz.
            if (!string.IsNullOrEmpty(actorUserId))
            {
                var threshold = DateTime.UtcNow.AddSeconds(-30);
                var recentRun = await _context.ActivityLogs
                    .Where(l => l.ActivityType == "proctor-auto-assign"
                             && l.UserId == actorUserId
                             && l.CreatedAt > threshold
                             && l.Message.Contains($"scenario #{scenarioId}."))
                    .OrderByDescending(l => l.CreatedAt)
                    .FirstOrDefaultAsync(cancellationToken);
                if (recentRun != null)
                {
                    var existing = await _context.ExamProctors
                        .Include(p => p.ExamRoom)
                        .Where(p => p.ExamRoom.ExamSession.ScenarioId == scenarioId)
                        .ToListAsync(cancellationToken);
                    var totalRooms = await _context.ExamRooms
                        .CountAsync(r => r.ExamSession.ScenarioId == scenarioId, cancellationToken);
                    return new ProctorAssignmentResultModel
                    {
                        ScenarioId = scenarioId,
                        TotalRooms = totalRooms,
                        AssignedProctors = existing.Count,
                        ChiefProctors = existing.Count(p => p.Role == ProctorRole.Basgozetmen),
                        RegularProctors = existing.Count(p => p.Role == ProctorRole.Gozetmen),
                        Warnings = new[] { "İdempotent: son otomatik atama yeniden kullanıldı." }
                    };
                }
            }

            var sessions = await _context.ExamSessions
                .Include(s => s.Exam).ThenInclude(e => e.Offering).ThenInclude(o => o.Instructor)
                .Include(s => s.Exam).ThenInclude(e => e.Offering).ThenInclude(o => o.Course)
                .Include(s => s.Rooms).ThenInclude(r => r.Proctors)
                .Include(s => s.TimeSlot)
                .Where(s => s.ScenarioId == scenarioId)
                .OrderBy(s => s.ExamDate).ThenBy(s => s.TimeSlot.StartTime)
                .ToListAsync(cancellationToken);

            if (sessions.Count == 0)
            {
                return new ProctorAssignmentResultModel { ScenarioId = scenarioId };
            }

            // Remove existing auto-assigned proctors
            var existingAutoProctors = sessions
                .SelectMany(s => s.Rooms)
                .SelectMany(r => r.Proctors)
                .Where(p => p.IsAutoAssigned)
                .ToList();
            if (existingAutoProctors.Count > 0)
            {
                _context.ExamProctors.RemoveRange(existingAutoProctors);
                await _context.SaveChangesAsync(cancellationToken);
            }

            // Get all instructors who can proctor
            // PROCTOR-DEPT (Sweep #19 tutarlılığı): actorDepartmentId verildiyse (bölüm-scoped çağrı)
            // gözetmen havuzunu o bölümün hocalarıyla sınırla — EE/INS hocası CENG sınavına atanmasın.
            // null (Root/SuperAdmin cross-dept) ise tüm üniversite havuzu korunur (geriye uyumlu).
            // Başgözetmen (courseInstructorId) offering'in kendi hocası olduğundan zaten doğru bölümdedir;
            // bu filtre yalnızca Gozetmen havuzunu kısıtlar, başgözetmen mantığına dokunmaz.
            var candidatesQuery = _context.Instructors.Where(i => i.CanProctor && i.IsActive);
            if (actorDepartmentId.HasValue)
            {
                candidatesQuery = candidatesQuery.Where(i => i.DepartmentId == actorDepartmentId.Value);
            }
            var proctorCandidates = await candidatesQuery.ToListAsync(cancellationToken);

            // Track proctor workload and slot occupancy
            var proctorWorkload = new Dictionary<int, int>(); // instructorId -> assignment count
            var proctorSlotOccupancy = new HashSet<string>(); // "instructorId:date:slotId"
            var roomInstructorPairs = new HashSet<string>(); // "roomId:instructorId" — same room duplicate guard
            var warnings = new List<string>();
            var totalAssigned = 0;
            var chiefCount = 0;
            var regularCount = 0;

            // BUG #1 tamamlayıcısı: Manual proctor satırları silinmiyor ama önceki implementasyonda
            // auto-assigner bunları görmediği için aynı slot'ta cross-room duplicate ya da aynı odaya
            // tekrar atama yapabiliyordu. Manuel kayıtları HashSet'lere seed et.
            var remainingManualProctors = sessions
                .SelectMany(s => s.Rooms.Select(r => new { Session = s, Room = r }))
                .SelectMany(rs => rs.Room.Proctors
                    .Where(p => !p.IsAutoAssigned)
                    .Select(p => new { rs.Session, rs.Room, Proctor = p }));

            foreach (var rmp in remainingManualProctors)
            {
                var slotKey = $"{rmp.Proctor.InstructorId}:{rmp.Session.ExamDate}:{rmp.Session.TimeSlotId}";
                proctorSlotOccupancy.Add(slotKey);
                roomInstructorPairs.Add($"{rmp.Room.Id}:{rmp.Proctor.InstructorId}");
                proctorWorkload[rmp.Proctor.InstructorId] = proctorWorkload.GetValueOrDefault(rmp.Proctor.InstructorId) + 1;
            }

            // 1. GEÇİŞ — Her sınava önce kendi ders hocasını Basgozetmen olarak yerleştir.
            // Tek geçişte (oturum oturum chief + gözetmen) yapıldığında, aynı tarih+slot'taki
            // önceki salon işlenirken sonraki sınavın hocası "boşta" görünüp o salona Gozetmen
            // olarak harcanıyor; ardından kendi sınavına başgözetmen olarak atanamıyordu
            // (ör. aynı saatte CENG303 + CENG309: CENG309 başgözetmensiz kalıyordu).
            foreach (var session in sessions)
            {
                var courseInstructorId = session.Exam.Offering.InstructorId;
                var dateSlotKey = $"{session.ExamDate}:{session.TimeSlotId}";

                foreach (var examRoom in session.Rooms)
                {
                    var chiefKey = $"{courseInstructorId}:{dateSlotKey}";
                    var chiefRoomKey = $"{examRoom.Id}:{courseInstructorId}";
                    if (!proctorSlotOccupancy.Contains(chiefKey)
                        && !roomInstructorPairs.Contains(chiefRoomKey))
                    {
                        _context.ExamProctors.Add(new ExamProctor
                        {
                            ExamRoomId = examRoom.Id,
                            InstructorId = courseInstructorId,
                            Role = ProctorRole.Basgozetmen,
                            IsAutoAssigned = true
                        });
                        proctorSlotOccupancy.Add(chiefKey);
                        roomInstructorPairs.Add(chiefRoomKey);
                        proctorWorkload[courseInstructorId] = proctorWorkload.GetValueOrDefault(courseInstructorId) + 1;
                        totalAssigned++;
                        chiefCount++;
                    }
                }

                // Hoca bu oturumun hiçbir salonunda yoksa (aynı saatte başka bir sınavda manuel
                // görevli vb.) sessizce geçme — kullanıcı elle düzeltebilsin diye uyar.
                if (session.Rooms.Count > 0
                    && !session.Rooms.Any(r => roomInstructorPairs.Contains($"{r.Id}:{courseInstructorId}")))
                {
                    warnings.Add($"{session.Exam.Offering.Course?.Code ?? $"Sınav #{session.ExamId}"} - {session.ExamDate:dd.MM.yyyy}: ders hocası aynı saatte başka bir görevde olduğu için başgözetmen atanamadı.");
                }
            }

            // 2. GEÇİŞ — Öğrenci sayısına göre ek Gozetmen ata (başgözetmenler artık rezerve).
            foreach (var session in sessions)
            {
                var courseInstructorId = session.Exam.Offering.InstructorId;
                var dateSlotKey = $"{session.ExamDate}:{session.TimeSlotId}";

                foreach (var examRoom in session.Rooms)
                {
                    // Assign additional Gozetmen based on student count
                    // Rule: 1 proctor per ~50 students (minimum 1 additional if >30 students)
                    var neededGozetmen = Math.Max(0, (examRoom.AllocatedStudents - 1) / 50);
                    if (examRoom.AllocatedStudents > 30 && neededGozetmen == 0)
                        neededGozetmen = 1;

                    // Sort candidates by workload (least loaded first), excluding course instructor and those already busy.
                    // Aynı odaya manuel olarak halihazırda atanmış adayları da hariç tut.
                    var availableCandidates = proctorCandidates
                        .Where(c => c.Id != courseInstructorId
                                 && !proctorSlotOccupancy.Contains($"{c.Id}:{dateSlotKey}")
                                 && !roomInstructorPairs.Contains($"{examRoom.Id}:{c.Id}"))
                        .OrderBy(c => proctorWorkload.GetValueOrDefault(c.Id))
                        .ToList();

                    var assigned = 0;
                    foreach (var candidate in availableCandidates)
                    {
                        if (assigned >= neededGozetmen) break;

                        _context.ExamProctors.Add(new ExamProctor
                        {
                            ExamRoomId = examRoom.Id,
                            InstructorId = candidate.Id,
                            Role = ProctorRole.Gozetmen,
                            IsAutoAssigned = true
                        });

                        proctorSlotOccupancy.Add($"{candidate.Id}:{dateSlotKey}");
                        roomInstructorPairs.Add($"{examRoom.Id}:{candidate.Id}");
                        proctorWorkload[candidate.Id] = proctorWorkload.GetValueOrDefault(candidate.Id) + 1;
                        totalAssigned++;
                        regularCount++;
                        assigned++;
                    }

                    if (assigned < neededGozetmen)
                    {
                        warnings.Add($"Salon {examRoom.RoomId} - {session.ExamDate:dd.MM.yyyy}: {neededGozetmen} gözetmen gerekiyordu, sadece {assigned} atanabildi.");
                    }
                }
            }

            await _context.SaveChangesAsync(cancellationToken);

            await _activityLogService.LogAsync(
                "proctor-auto-assign",
                "ExamProctor",
                $"Auto-assigned {totalAssigned} proctors for scenario #{scenarioId}.",
                actorUserId,
                actorDepartmentId);

            return new ProctorAssignmentResultModel
            {
                ScenarioId = scenarioId,
                TotalRooms = sessions.SelectMany(s => s.Rooms).Count(),
                AssignedProctors = totalAssigned,
                ChiefProctors = chiefCount,
                RegularProctors = regularCount,
                Warnings = warnings
            };
        }

        // ─── Private: View Builder ──────────────────────────────────────────────────

        private async Task<ExamScheduleViewModel> BuildExamViewAsync(int scenarioId, string viewType, int filterId, Func<ExamSession, bool> predicate, CancellationToken cancellationToken)
        {
            var scenario = await _context.ScheduleScenarios.FirstOrDefaultAsync(s => s.Id == scenarioId, cancellationToken)
                ?? throw new KeyNotFoundException("Sınav çizelgesi senaryosu bulunamadı.");

            var sessions = await _context.ExamSessions
                .Include(s => s.Exam).ThenInclude(e => e.Offering).ThenInclude(o => o.Course)
                .Include(s => s.Exam).ThenInclude(e => e.Offering).ThenInclude(o => o.Instructor)
                .Include(s => s.Exam).ThenInclude(e => e.Offering).ThenInclude(o => o.StudentGroup)
                .Include(s => s.TimeSlot)
                .Include(s => s.Rooms).ThenInclude(r => r.Room)
                .Include(s => s.Rooms).ThenInclude(r => r.Proctors).ThenInclude(p => p.Instructor)
                .Where(s => s.ScenarioId == scenarioId)
                .ToListAsync(cancellationToken);

            return new ExamScheduleViewModel
            {
                ScenarioId = scenarioId,
                SemesterId = scenario.TermId,
                ViewType = viewType,
                FilterId = filterId,
                Items = sessions
                    .Where(predicate)
                    .OrderBy(s => s.ExamDate)
                    .ThenBy(s => s.TimeSlot.StartTime)
                    .Select(s => new ExamScheduleCellModel
                    {
                        ExamSessionId = s.Id,
                        ExamId = s.ExamId,
                        ExamDate = s.ExamDate,
                        TimeSlotId = s.TimeSlotId,
                        CourseCode = s.Exam.Offering.Course.Code,
                        CourseName = s.Exam.Offering.Course.Name,
                        ExamType = s.Exam.ExamType.ToString(),
                        DurationMinutes = s.Exam.DurationMinutes,
                        InstructorName = s.Exam.Offering.Instructor.FullName,
                        StudentGroupCode = s.Exam.Offering.StudentGroup.Code,
                        DayOfWeek = s.TimeSlot.DayOfWeek,
                        StartTime = s.TimeSlot.StartTime,
                        EndTime = s.TimeSlot.EndTime,
                        Rooms = s.Rooms.Select(r => new ExamRoomAllocationModel
                        {
                            ExamRoomId = r.Id,
                            RoomCode = r.Room.Code,
                            AllocatedStudents = r.AllocatedStudents,
                            Proctors = r.Proctors
                                .OrderByDescending(p => p.Role == Entities.Enums.ProctorRole.Basgozetmen)
                                .Select(p => new ExamProctorModel
                                {
                                    InstructorName = p.Instructor != null ? p.Instructor.FullName : string.Empty,
                                    Role = p.Role.ToString()
                                }).ToList()
                        }).ToList()
                    })
                    .ToList()
            };
        }

        // ─── Private: OR-Tools CP-SAT Solver ────────────────────────────────────────

        private ExamSolverResult TrySolveExamsWithOrTools(
            IReadOnlyCollection<ExamUnit> units,
            IReadOnlyCollection<Room> rooms,
            IReadOnlyCollection<DateOnly> examDates,
            IReadOnlyDictionary<DayOfWeek, List<TimeSlot>> timeSlotsPerDay,
            int minGapDays,
            int timeoutSeconds)
        {
            var dateSlots = BuildDateSlotPairs(examDates, timeSlotsPerDay);
            if (dateSlots.Count == 0)
            {
                return ExamSolverResult.Infeasible("Uygun tarih+saat kombinasyonu bulunamadı.");
            }

            var model = new CpModel();
            // x[u,ds] = 1 ise u sınav birimi ds tarih-slot'una atanır
            var x = new Dictionary<(int UnitId, int DateSlotIndex), BoolVar>();

            foreach (var unit in units)
            {
                var varsForUnit = new List<BoolVar>();
                for (var ds = 0; ds < dateSlots.Count; ds++)
                {
                    var v = model.NewBoolVar($"x_{unit.Id}_{ds}");
                    x[(unit.Id, ds)] = v;
                    varsForUnit.Add(v);
                }
                // Her birim tam olarak bir tarih-slot'a atanır
                model.Add(LinearExpr.Sum(varsForUnit) == 1);
            }

            // Birimleri grup/eğitmen kimliğine göre indeksle (bir birim birden çok grup/eğitmen kapsar).
            var unitsByGroup = new Dictionary<int, List<ExamUnit>>();
            foreach (var unit in units)
            {
                foreach (var gid in unit.StudentGroupIds)
                {
                    if (!unitsByGroup.TryGetValue(gid, out var list)) { list = new List<ExamUnit>(); unitsByGroup[gid] = list; }
                    list.Add(unit);
                }
            }
            var unitsByInstructor = new Dictionary<int, List<ExamUnit>>();
            foreach (var unit in units)
            {
                foreach (var iid in unit.InstructorIds)
                {
                    if (!unitsByInstructor.TryGetValue(iid, out var list)) { list = new List<ExamUnit>(); unitsByInstructor[iid] = list; }
                    list.Add(unit);
                }
            }

            // Kısıt: Aynı öğrenci grubunun iki sınavı aynı tarih-slot'ta olamaz.
            foreach (var groupUnits in unitsByGroup.Values.Where(g => g.Count > 1))
            {
                for (var ds = 0; ds < dateSlots.Count; ds++)
                {
                    var vars = groupUnits.Select(u => x[(u.Id, ds)]).ToList();
                    model.Add(LinearExpr.Sum(vars) <= 1);
                }
            }

            // Kısıt: Aynı eğitmenin iki sınavı aynı tarih-slot'ta olamaz.
            foreach (var instrUnits in unitsByInstructor.Values.Where(g => g.Count > 1))
            {
                for (var ds = 0; ds < dateSlots.Count; ds++)
                {
                    var vars = instrUnits.Select(u => x[(u.Id, ds)]).ToList();
                    model.Add(LinearExpr.Sum(vars) <= 1);
                }
            }

            // Kısıt: Oda kapasitesi — her tarih-slot'taki toplam öğrenci, toplam sınav kapasitesini aşamaz.
            var totalExamCapacity = rooms.Sum(r => r.CapacityExam);
            for (var ds = 0; ds < dateSlots.Count; ds++)
            {
                var weightedVars = new List<LinearExpr>();
                foreach (var unit in units)
                {
                    if (unit.StudentCount > 0)
                    {
                        weightedVars.Add(x[(unit.Id, ds)] * unit.StudentCount);
                    }
                }
                if (weightedVars.Count > 0)
                {
                    model.Add(LinearExpr.Sum(weightedVars) <= totalExamCapacity);
                }
            }

            // Yumuşak kısıt: Aynı öğrenci grubunun sınavları arasında minimum gün boşluğu.
            // Bir grubu paylaşan birim çiftleri için (çift tekrarını önlemek üzere) bir kez ceza eklenir.
            var penalties = new List<LinearExpr>();
            if (minGapDays > 0)
            {
                var gapPairs = new HashSet<(int, int)>();
                foreach (var groupUnits in unitsByGroup.Values.Where(g => g.Count > 1))
                {
                    for (var i = 0; i < groupUnits.Count; i++)
                    {
                        for (var j = i + 1; j < groupUnits.Count; j++)
                        {
                            var a = groupUnits[i];
                            var b = groupUnits[j];
                            var pair = a.Id < b.Id ? (a.Id, b.Id) : (b.Id, a.Id);
                            if (!gapPairs.Add(pair)) continue; // bu çift başka bir ortak grupta zaten cezalandırıldı
                            for (var ds1 = 0; ds1 < dateSlots.Count; ds1++)
                            {
                                for (var ds2 = 0; ds2 < dateSlots.Count; ds2++)
                                {
                                    var dayDiff = Math.Abs(dateSlots[ds1].Date.DayNumber - dateSlots[ds2].Date.DayNumber);
                                    if (dayDiff > 0 && dayDiff < minGapDays)
                                    {
                                        var penaltyVar = model.NewBoolVar($"gap_{pair.Item1}_{pair.Item2}_{ds1}_{ds2}");
                                        model.Add(x[(a.Id, ds1)] + x[(b.Id, ds2)] - 1 <= penaltyVar);
                                        penalties.Add(penaltyVar * (minGapDays - dayDiff) * 10);
                                    }
                                }
                            }
                        }
                    }
                }
            }

            // Yumuşak kısıt: Sınavları günlere YAY — bir grubun AYNI GÜNDE birden çok sınavı olmasını
            // cezalandır (öğrenciye günde tek sınav idealdir). Min-gap günler-arası boşluğu zorluyordu
            // ama aynı-gün kümelenmesini (dayDiff=0) açık bırakıyordu; bu kısıt onu kapatıp yayılımı
            // artırır. Yumuşak: fizibiliteyi bozmaz, yalnız çözücüyü yaymaya iter.
            var distinctDates = dateSlots.Select(p => p.Date).Distinct().ToList();
            if (distinctDates.Count > 1)
            {
                foreach (var kv in unitsByGroup.Where(g => g.Value.Count > 1))
                {
                    foreach (var date in distinctDates)
                    {
                        var dayVars = new List<BoolVar>();
                        foreach (var u in kv.Value)
                        {
                            for (var ds = 0; ds < dateSlots.Count; ds++)
                            {
                                if (dateSlots[ds].Date == date)
                                {
                                    dayVars.Add(x[(u.Id, ds)]);
                                }
                            }
                        }
                        if (dayVars.Count <= 1) continue;
                        var excess = model.NewIntVar(0, dayVars.Count, $"examspread_{kv.Key}_{date.DayNumber}");
                        model.Add(LinearExpr.Sum(dayVars) - 1 <= excess);
                        penalties.Add(excess * SameDayExamPenalty);
                    }
                }
            }

            if (penalties.Count > 0)
            {
                model.Minimize(LinearExpr.Sum(penalties));
            }

            var solver = new CpSolver
            {
                StringParameters = $"max_time_in_seconds:{Math.Max(10, timeoutSeconds)}"
            };
            var status = solver.Solve(model);

            if (status != CpSolverStatus.Optimal && status != CpSolverStatus.Feasible)
            {
                return ExamSolverResult.Infeasible($"OR-Tools çözücüsü {status} durumunu döndürdü.");
            }

            var assignments = new List<ExamAssignment>();
            // Aynı (tarih, saat dilimi) içinde tahsis edilmiş odaları izle ki iki eş zamanlı sınava
            // aynı oda atanmasın (toplam kapasite kısıtı modelde var; oda paylaşımı burada engellenir).
            var roomsUsedByDateSlot = new Dictionary<(DateOnly, int), HashSet<int>>();
            foreach (var unit in units)
            {
                for (var ds = 0; ds < dateSlots.Count; ds++)
                {
                    if (solver.Value(x[(unit.Id, ds)]) == 1)
                    {
                        var key = (dateSlots[ds].Date, dateSlots[ds].TimeSlot.Id);
                        if (!roomsUsedByDateSlot.TryGetValue(key, out var usedRooms))
                        {
                            usedRooms = new HashSet<int>();
                            roomsUsedByDateSlot[key] = usedRooms;
                        }
                        var roomAllocations = AllocateRooms(unit.StudentCount, rooms, usedRooms);
                        // CP-SAT kapasiteyi yalnızca TOPLAM olarak kısıtlar; ayrık oda paketlemesini
                        // doğrulamaz. Bu slot'ta boş odalar birimin öğrencisini karşılamıyorsa CP-SAT
                        // çözümü gerçekte oda-uygun değildir → oda farkındalıklı açgözlü çözücüye devret
                        // (aksi halde öğrenciler sessizce yersiz kalır).
                        if (roomAllocations.Sum(r => (int)r.StudentCount) < unit.StudentCount)
                        {
                            return ExamSolverResult.Infeasible("Oda yerleşimi yetersiz (ayrık oda paketleme); açgözlü çözücüye geçiliyor.");
                        }
                        foreach (var ra in roomAllocations) usedRooms.Add(ra.Room.Id);
                        assignments.Add(new ExamAssignment(
                            unit,
                            dateSlots[ds].Date,
                            dateSlots[ds].TimeSlot,
                            roomAllocations
                        ));
                        break;
                    }
                }
            }

            return ExamSolverResult.Feasible(assignments, (int)(penalties.Count > 0 ? solver.ObjectiveValue : 0));
        }

        private ExamSolverResult TrySolveExamsGreedy(
            IReadOnlyCollection<ExamUnit> units,
            IReadOnlyCollection<Room> rooms,
            IReadOnlyCollection<DateOnly> examDates,
            IReadOnlyDictionary<DayOfWeek, List<TimeSlot>> timeSlotsPerDay,
            int minGapDays)
        {
            var dateSlots = BuildDateSlotPairs(examDates, timeSlotsPerDay);
            if (dateSlots.Count == 0)
            {
                return ExamSolverResult.Infeasible("Uygun tarih+saat kombinasyonu bulunamadı.");
            }

            // En kısıtlı birim önce (çok öğrenci / çok slot).
            var sortedUnits = units
                .OrderByDescending(u => u.StudentCount)
                .ThenByDescending(u => u.RequiredSlots)
                .ToList();

            var assignments = new List<ExamAssignment>();
            var groupDates = new Dictionary<int, List<DateOnly>>();                       // groupId -> atanmış tarihler
            var groupSlotTaken = new HashSet<(int GroupId, DateOnly Date, int SlotId)>();
            var instructorSlotTaken = new HashSet<(int InstructorId, DateOnly Date, int SlotId)>();
            var dateSlotCapacityUsed = new Dictionary<int, int>();                        // dateSlotIndex -> atanmış öğrenci
            var roomsUsedByDs = new Dictionary<int, HashSet<int>>();                      // dateSlotIndex -> tahsis edilmiş odalar

            var totalExamCapacity = rooms.Sum(r => r.CapacityExam);

            foreach (var unit in sortedUnits)
            {
                var placed = false;

                for (var ds = 0; ds < dateSlots.Count; ds++)
                {
                    var date = dateSlots[ds].Date;
                    var slot = dateSlots[ds].TimeSlot;

                    // Aynı slot'ta birimin gruplarından biri zaten sınavda mı?
                    if (unit.StudentGroupIds.Any(g => groupSlotTaken.Contains((g, date, slot.Id))))
                        continue;

                    // Min gün boşluğu: birimin herhangi bir grubu için yakın tarih var mı?
                    if (minGapDays > 0 && unit.StudentGroupIds.Any(g =>
                            groupDates.TryGetValue(g, out var gd) && gd.Any(d => d != date && Math.Abs(d.DayNumber - date.DayNumber) < minGapDays)))
                        continue;

                    // Aynı slot'ta birimin eğitmenlerinden biri zaten sınavda mı?
                    if (unit.InstructorIds.Any(i => instructorSlotTaken.Contains((i, date, slot.Id))))
                        continue;

                    // Oda kapasitesi
                    var currentUsed = dateSlotCapacityUsed.GetValueOrDefault(ds, 0);
                    if (currentUsed + unit.StudentCount > totalExamCapacity)
                        continue;

                    // Bu date-slot'ta dolu odaları atlayarak tahsis et; yeterli BOŞ oda yoksa sonraki slot'a geç.
                    if (!roomsUsedByDs.TryGetValue(ds, out var usedRooms))
                    {
                        usedRooms = new HashSet<int>();
                    }
                    var roomAllocations = AllocateRooms(unit.StudentCount, rooms, usedRooms);
                    if (roomAllocations.Sum(r => (int)r.StudentCount) < unit.StudentCount)
                        continue;

                    // Birimi yerleştir
                    foreach (var ra in roomAllocations) usedRooms.Add(ra.Room.Id);
                    roomsUsedByDs[ds] = usedRooms;
                    assignments.Add(new ExamAssignment(unit, date, slot, roomAllocations));

                    foreach (var g in unit.StudentGroupIds)
                    {
                        groupSlotTaken.Add((g, date, slot.Id));
                        if (!groupDates.TryGetValue(g, out var gd)) { gd = new List<DateOnly>(); groupDates[g] = gd; }
                        gd.Add(date);
                    }
                    foreach (var i in unit.InstructorIds) instructorSlotTaken.Add((i, date, slot.Id));
                    dateSlotCapacityUsed[ds] = currentUsed + unit.StudentCount;

                    placed = true;
                    break;
                }

                if (!placed)
                {
                    // Neyin kısıtladığını söyle: kapasite mi, derslik mi, zaman/slot mu, çakışma mı?
                    var why = DiagnoseUnplaceable(unit, dateSlots, rooms, groupSlotTaken, groupDates, instructorSlotTaken, minGapDays);
                    return ExamSolverResult.Infeasible(
                        $"\"{unit.CourseCode}\" ({unit.ExamType}) sınavı yerleştirilemedi: {why}");
                }
            }

            return ExamSolverResult.Feasible(assignments, 0);
        }

        // Bir sınav birimi yerleştirilemediğinde DARBOĞAZI insan-okur biçimde açıklar:
        // toplam kapasite / derslik / zaman-slot / grup-eğitmen çakışması. Kullanıcı "neyi
        // düzelteceğini" (derslik ekle, tarih aralığını genişlet, min. boşluğu azalt) anlar.
        private static string DiagnoseUnplaceable(
            ExamUnit unit,
            IReadOnlyList<DateSlotPair> dateSlots,
            IReadOnlyCollection<Room> rooms,
            HashSet<(int GroupId, DateOnly Date, int SlotId)> groupSlotTaken,
            Dictionary<int, List<DateOnly>> groupDates,
            HashSet<(int InstructorId, DateOnly Date, int SlotId)> instructorSlotTaken,
            int minGapDays)
        {
            var totalExamCapacity = rooms.Sum(r => r.CapacityExam);
            var ctx = $"(toplam {dateSlots.Count} tarih-saat dilimi, {rooms.Count} derslik, {totalExamCapacity} sınav kapasitesi, min. {minGapDays} gün boşluk)";

            // 1) Tek başına toplam kapasiteyi aşıyorsa kesin darboğaz odur.
            if (unit.StudentCount > totalExamCapacity)
            {
                return $"toplam derslik sınav kapasitesi ({totalExamCapacity}) bu dersin {unit.StudentCount} öğrencisini almıyor — daha fazla/daha büyük derslik ekleyin {ctx}.";
            }

            // 2) Her tarih-slot'un neden reddedildiğini say; en baskın nedeni bildir.
            int groupClash = 0, gap = 0, instrClash = 0, roomCap = 0;
            foreach (var pair in dateSlots)
            {
                var d = pair.Date;
                var slotId = pair.TimeSlot.Id;
                if (unit.StudentGroupIds.Any(g => groupSlotTaken.Contains((g, d, slotId))))
                {
                    groupClash++;
                }
                else if (minGapDays > 0 && unit.StudentGroupIds.Any(g =>
                             groupDates.TryGetValue(g, out var gd) && gd.Any(x => x != d && Math.Abs(x.DayNumber - d.DayNumber) < minGapDays)))
                {
                    gap++;
                }
                else if (unit.InstructorIds.Any(i => instructorSlotTaken.Contains((i, d, slotId))))
                {
                    instrClash++;
                }
                else
                {
                    // Çakışma yok ama yine de yerleşemedi → o slotta yeterli boş derslik/kapasite kalmamış.
                    roomCap++;
                }
            }

            var reasons = new List<(string Label, int Count)>
            {
                ("uygun zaman dilimlerinde yeterli boş derslik kalmamış (derslik darboğazı) — derslik ekleyin ya da sınav tarih aralığını genişletin", roomCap),
                ("öğrenci grubu başka sınavlarla aynı güne/saate denk geliyor — tarih aralığını genişletin", groupClash),
                ($"minimum gün boşluğu ({minGapDays} gün) uygun gün bırakmıyor — tarih aralığını genişletin veya min. gün boşluğunu azaltın", gap),
                ("öğretim elemanı aynı anda başka bir sınavda — tarih aralığını genişletin", instrClash)
            };
            var top = reasons.OrderByDescending(r => r.Count).First();
            return $"{top.Label} {ctx}.";
        }

        // ─── Private: Helpers ────────────────────────────────────────────────────────

        // occupiedRoomIds: aynı tarih+saat diliminde başka bir sınava ZATEN tahsis edilmiş odalar —
        // bunlar atlanır ki aynı fiziksel oda eş zamanlı iki sınava atanmasın (ExamRoom unique index
        // farklı ExamSession'lar olduğu için bunu engellemez; çakışmayı burada önlüyoruz).
        private static List<RoomAllocation> AllocateRooms(int studentCount, IReadOnlyCollection<Room> rooms, ISet<int>? occupiedRoomIds = null)
        {
            var allocations = new List<RoomAllocation>();
            var remaining = studentCount;

            foreach (var room in rooms.OrderByDescending(r => r.CapacityExam))
            {
                if (remaining <= 0) break;
                if (occupiedRoomIds != null && occupiedRoomIds.Contains(room.Id)) continue;

                var allocated = (short)Math.Min(remaining, room.CapacityExam);
                allocations.Add(new RoomAllocation(room, allocated));
                remaining -= allocated;
            }

            return allocations;
        }

        private static List<DateSlotPair> BuildDateSlotPairs(IReadOnlyCollection<DateOnly> examDates, IReadOnlyDictionary<DayOfWeek, List<TimeSlot>> timeSlotsPerDay)
        {
            var pairs = new List<DateSlotPair>();
            foreach (var date in examDates.OrderBy(d => d))
            {
                if (timeSlotsPerDay.TryGetValue(date.DayOfWeek, out var slots))
                {
                    foreach (var slot in slots)
                    {
                        pairs.Add(new DateSlotPair(date, slot));
                    }
                }
            }
            return pairs;
        }

        private static List<DateOnly> BuildExamDates(DateOnly start, DateOnly end)
        {
            var dates = new List<DateOnly>();
            for (var d = start; d <= end; d = d.AddDays(1))
            {
                // Skip weekends
                if (d.DayOfWeek != DayOfWeek.Saturday && d.DayOfWeek != DayOfWeek.Sunday)
                {
                    dates.Add(d);
                }
            }
            return dates;
        }

        // Sınavı tanımlı olmayan ders için otomatik üretilen sınavın varsayılan süresi (dk).
        private const short DefaultExamDurationMinutes = 60;

        // Bir grubun AYNI GÜNDE birden çok sınavı olmasının yumuşak cezası (sınavları günlere yayma).
        private const int SameDayExamPenalty = 50;

        // Sınav türü filtresini string'den ExamType?'a çevirir (boş/geçersiz → null = tüm türler).
        private static ExamType? ParseExamType(string? value) =>
            Enum.TryParse<ExamType>(value, ignoreCase: true, out var t) ? t : (ExamType?)null;

        // Seçilen offering'leri DERS BAZINDA sınav birimlerine (ExamUnit) dönüştürür.
        // - "Ders başına tek sınav": aynı dersin tüm şubeleri (offering) tek birimde birleşir;
        //   öğrenci sayısı şubelerin (farklı gruplarının) toplamı, çakışma kontrolü tüm
        //   grup/eğitmenlerin BİRLEŞİMİ üzerinden yapılır → aynı ders artık birden çok kez çıkmaz.
        // - Sınav türü (Vize/Final/Bütünleme) korunur: ders+tür başına bir birim üretilir, böylece
        //   bir dersin farklı türdeki sınavları (ayrı tarihlerde) sessizce kaybolmaz.
        // - Otomatik oluşturma: offering-subset (seçim) verildiğinde, sınavı hiç tanımlı olmayan
        //   seçili dersler için varsayılan bir Final sınavı yaratılır (persistNewExams=true ise DB'ye
        //   yazılır) → "seçili dersler programa dahil edilmedi" sorunu giderilir.
        // - Güvenlik: departmentId verilirse Course.DepartmentId ile daraltılır (cross-dept koruma);
        //   subset YALNIZCA daraltır (yabancı offering id'si dept filtresiyle elenir).
        // Döner: birimler + bu çağrıda OTOMATİK oluşturulup DB'ye yazılan sınavların id'leri
        // (çözüm infeasible olursa yetim kalmasınlar diye SolveAsync geri alabilir).
        private async Task<(List<ExamUnit> Units, List<int> CreatedExamIds)> BuildExamUnitsAsync(
            int semesterId, CancellationToken cancellationToken, int? departmentId, IEnumerable<int>? offeringIds, bool persistNewExams, ExamType? examTypeFilter = null)
        {
            var offeringIdList = offeringIds?.ToList();
            var hasSubset = offeringIdList != null && offeringIdList.Count > 0;

            var offeringsQuery = _context.Offerings
                .Include(o => o.Course)
                .Include(o => o.Instructor)
                .Include(o => o.StudentGroup)
                .Where(o => o.TermId == semesterId);
            if (departmentId.HasValue)
            {
                offeringsQuery = offeringsQuery.Where(o => o.Course.DepartmentId == departmentId.Value);
            }
            if (hasSubset)
            {
                offeringsQuery = offeringsQuery.Where(o => offeringIdList!.Contains(o.Id));
            }
            var offerings = await offeringsQuery.ToListAsync(cancellationToken);
            if (offerings.Count == 0)
            {
                return (new List<ExamUnit>(), new List<int>());
            }

            var loadedOfferingIds = offerings.Select(o => o.Id).ToList();
            var existingExams = await _context.Exams
                .Where(e => loadedOfferingIds.Contains(e.OfferingId))
                .ToListAsync(cancellationToken);

            var newExams = new List<Exam>();
            var units = new List<ExamUnit>();

            foreach (var courseGroup in offerings.GroupBy(o => o.CourseId).OrderBy(g => g.First().Course.Code))
            {
                var courseOfferings = courseGroup.ToList();
                var courseOfferingIds = courseOfferings.Select(o => o.Id).ToHashSet();
                var courseExams = existingExams.Where(e => courseOfferingIds.Contains(e.OfferingId)).ToList();

                List<ExamType> types;
                if (examTypeFilter.HasValue)
                {
                    // Sınav türü seçildi (örn. yalnızca Final): ders başına TEK sınav (o tür) → Vize/Final
                    // karışmaz. O türde sınavı yoksa ve seçim (subset) verildiyse otomatik oluştur.
                    var wanted = examTypeFilter.Value;
                    if (!courseExams.Any(e => e.ExamType == wanted))
                    {
                        if (!hasSubset)
                        {
                            continue; // dönemin tamamı modunda, o türde sınavı olmayan dersi atla
                        }
                        var canonical = courseOfferings.OrderBy(o => o.Id).First();
                        var created = new Exam
                        {
                            OfferingId = canonical.Id,
                            ExamType = wanted,
                            DurationMinutes = DefaultExamDurationMinutes,
                            RequiredSlots = 1
                        };
                        newExams.Add(created);
                        courseExams.Add(created);
                    }
                    types = new List<ExamType> { wanted };
                }
                else
                {
                    // Tür seçilmedi → eski davranış: dersin mevcut tüm türleri; hiç sınavı yoksa varsayılan Final.
                    types = courseExams.Select(e => e.ExamType).Distinct().ToList();
                    if (types.Count == 0)
                    {
                        if (!hasSubset)
                        {
                            continue;
                        }
                        var canonical = courseOfferings.OrderBy(o => o.Id).First();
                        var created = new Exam
                        {
                            OfferingId = canonical.Id,
                            ExamType = ExamType.Final,
                            DurationMinutes = DefaultExamDurationMinutes,
                            RequiredSlots = 1
                        };
                        newExams.Add(created);
                        courseExams.Add(created);
                        types.Add(ExamType.Final);
                    }
                }

                // Dersin tüm şubelerinin (farklı) öğrenci gruplarının toplam öğrenci sayısı.
                var groupIds = courseOfferings.Select(o => o.StudentGroupId).Distinct().ToList();
                var instructorIds = courseOfferings.Select(o => o.InstructorId).Distinct().ToList();
                var studentCount = courseOfferings
                    .GroupBy(o => o.StudentGroupId)
                    .Sum(g => g.First().StudentGroup?.StudentCount ?? g.First().ExpectedEnrollment);

                foreach (var type in types)
                {
                    var representative = courseExams
                        .Where(e => e.ExamType == type)
                        .OrderBy(e => e.Id == 0 ? int.MaxValue : e.Id) // mevcut sınavı yeni (Id=0) olana tercih et
                        .First();
                    var requiredSlots = courseExams.Where(e => e.ExamType == type).Max(e => e.RequiredSlots);

                    units.Add(new ExamUnit
                    {
                        CourseId = courseGroup.Key,
                        CourseCode = courseOfferings[0].Course.Code,
                        ExamType = type,
                        RepresentativeExam = representative,
                        StudentGroupIds = groupIds,
                        InstructorIds = instructorIds,
                        StudentCount = studentCount,
                        RequiredSlots = requiredSlots
                    });
                }
            }

            var createdExamIds = new List<int>();
            if (persistNewExams && newExams.Count > 0)
            {
                _context.Exams.AddRange(newExams);
                await _context.SaveChangesAsync(cancellationToken);
                // SaveChanges sonrası newExams gerçek Id alır; ExamUnit.RepresentativeExam aynı nesne
                // referansı olduğundan Id otomatik güncellenir (çözücü değişken anahtarı için gerekli).
                createdExamIds = newExams.Select(e => e.Id).ToList();
            }

            return (units, createdExamIds);
        }

        private async Task<Semester> ResolveSemesterAsync(int? semesterId, CancellationToken cancellationToken)
        {
            Semester? semester;
            if (semesterId.HasValue)
            {
                semester = await _context.Semesters.FirstOrDefaultAsync(s => s.Id == semesterId.Value, cancellationToken);
            }
            else
            {
                semester = await _context.Semesters.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            }
            return semester ?? throw new KeyNotFoundException("Semester not found.");
        }

        // ─── Private: Internal Models ────────────────────────────────────────────────

        private sealed record DateSlotPair(DateOnly Date, TimeSlot TimeSlot);
        private sealed record RoomAllocation(Room Room, short StudentCount);
        private sealed record ExamAssignment(ExamUnit Unit, DateOnly Date, TimeSlot TimeSlot, List<RoomAllocation> RoomAllocations);

        // Bir sınav birimi: bir DERSin (Course) belirli türdeki (Vize/Final/Bütünleme) sınavı; dersin
        // TÜM şubelerini (offering) kapsar. Çözücü bunu tek bir sınav gibi planlar → "ders başına tek sınav".
        private sealed class ExamUnit
        {
            public int CourseId { get; init; }
            public string CourseCode { get; init; } = string.Empty;
            public ExamType ExamType { get; init; }
            public Exam RepresentativeExam { get; init; } = null!; // ExamSession'ın bağlanacağı temsilci sınav
            public IReadOnlyCollection<int> StudentGroupIds { get; init; } = Array.Empty<int>();
            public IReadOnlyCollection<int> InstructorIds { get; init; } = Array.Empty<int>();
            public int StudentCount { get; init; }
            public byte RequiredSlots { get; init; } = 1;
            // Çözücü değişken adı için benzersiz anahtar — her birimin temsilci sınavı farklıdır.
            public int Id => RepresentativeExam.Id;
        }

        private sealed class ExamSolverResult
        {
            public bool IsFeasible { get; private init; }
            public IReadOnlyCollection<ExamAssignment> Assignments { get; private init; } = Array.Empty<ExamAssignment>();
            public IReadOnlyCollection<string> Messages { get; private init; } = Array.Empty<string>();
            public int TotalPenalty { get; private init; }

            public static ExamSolverResult Infeasible(string message) => new()
            {
                IsFeasible = false,
                Messages = new[] { message }
            };

            public static ExamSolverResult Feasible(IReadOnlyCollection<ExamAssignment> assignments, int totalPenalty) => new()
            {
                IsFeasible = true,
                Assignments = assignments,
                TotalPenalty = totalPenalty
            };
        }
    }
}
