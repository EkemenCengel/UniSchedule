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
    public class ScheduleService : IScheduleService
    {
        private readonly AppDbContext _context;
        private readonly IActivityLogService _activityLogService;

        public ScheduleService(AppDbContext context, IActivityLogService activityLogService)
        {
            _context = context;
            _activityLogService = activityLogService;
        }

        public async Task<SchedulePreflightResultModel> PreflightAsync(int? semesterId, int? actorDepartmentId = null, IEnumerable<int>? offeringIds = null, CancellationToken cancellationToken = default)
        {
            // TERM-01: offering AcademicTerm-keyed (termId); ayar/müsaitlik legacy Semester-keyed (semester).
            var termId = await ResolveTermIdAsync(semesterId, cancellationToken);
            var semester = await ResolveOrCreateLegacySemesterAsync(termId, cancellationToken);
            var result = new SchedulePreflightResultModel();

            // Sweep #19: bölüm-bazlı scope. Asistan/DC için sadece kendi bölümünün
            // açılan dersleri preflight'a girer — gereksiz uyarı/kapsam genişletmesi olmaz.
            // offeringIds verilirse (offering-subset) preflight de yalnız o alt kümeyi denetler —
            // solve ile AYNI kümeyi görmeli.
            var offerings = await GetSemesterOfferingsQuery(termId, actorDepartmentId, offeringIds).ToListAsync(cancellationToken);
            var rooms = await _context.Rooms.OrderBy(r => r.Code).ToListAsync(cancellationToken);
            var timeSlots = await _context.TimeSlots.OrderBy(t => t.DayOfWeek).ThenBy(t => t.SlotOrder).ToListAsync(cancellationToken);

            if (offerings.Count == 0)
            {
                result.Issues.Add(new PreflightIssueModel { Code = "no-offerings", Message = "Seçili dönem için açılan ders bulunamadı." });
                return result;
            }

            if (rooms.Count == 0)
            {
                result.Issues.Add(new PreflightIssueModel { Code = "no-rooms", Message = "Çözüm öncesi en az bir derslik tanımlı olmalıdır." });
            }

            if (timeSlots.Count == 0)
            {
                result.Issues.Add(new PreflightIssueModel { Code = "no-time-slots", Message = "Çözüm öncesi en az bir zaman dilimi tanımlı olmalıdır." });
                return result;
            }

            var settings = await GetConstraintSettingAsync(semester.Id, cancellationToken);
            var constraints = await GetActiveConstraintWeightsAsync(cancellationToken);
            var availability = await GetAvailabilityMapAsync(semester.Id, cancellationToken);

            foreach (var offering in offerings)
            {
                var placements = BuildPlacements(offering, rooms, timeSlots, settings, constraints, availability);
                if (placements.Count == 0)
                {
                    result.Issues.Add(new PreflightIssueModel
                    {
                        Code = "no-placement",
                        Message = $"{offering.Course.Code} dersi için uygun yerleştirme adayı yok.",
                        OfferingId = offering.Id
                    });
                }
            }

            return result;
        }

        public async Task<ScheduleSummaryModel> SolveAsync(ScheduleSolveRequestModel request, string? actorUserId, int? actorDepartmentId, CancellationToken cancellationToken = default)
        {
            // TERM-01: termId (AcademicTerm) offering/preflight için; semester (legacy) Schedule/ayar/müsaitlik için.
            var termId = await ResolveTermIdAsync(request.SemesterId, cancellationToken);
            var semester = await ResolveOrCreateLegacySemesterAsync(termId, cancellationToken);

            // IDEMPOTENCY: Kullanıcı üst üste basarsa (ör. ağ gecikmesi nedeniyle ikinci tık),
            // son 30 saniye içinde AYNI USER tarafından AYNI SEMESTER için yaratılmış bir draft
            // varsa onu yeniden döndür. OR-Tools'u tekrar çalıştırmaktan tasarruf eder, kullanıcı
            // beklemez, DB'de duplicate schedule birikmez. PublishAfterSolve veya OverwriteExistingDraft
            // değişse de kısa pencere içinde idempotent — değişiklik istiyorsa 30sn sonra dener.
            // ANCAK belirli bir offering-subset istendiyse pencereyi ATLA: farklı bir ders seçimiyle
            // tekrar solve edildiğinde eski (farklı kapsamlı) draft yanlışlıkla döndürülmesin.
            var hasOfferingSubset = request.OfferingIds != null && request.OfferingIds.Count > 0;
            if (!hasOfferingSubset && !string.IsNullOrEmpty(actorUserId))
            {
                var idempotencyThreshold = DateTime.UtcNow.AddSeconds(-30);
                var recentDraft = await _context.Schedules
                    .Where(s => s.SemesterId == semester.Id
                             && s.Status == ScheduleStatus.Draft
                             && s.CreatedByUserId == actorUserId
                             && s.CreatedAt > idempotencyThreshold)
                    .OrderByDescending(s => s.CreatedAt)
                    .FirstOrDefaultAsync(cancellationToken);
                if (recentDraft != null)
                {
                    return await BuildSummaryAsync(recentDraft.Id, cancellationToken);
                }
            }

            var preflight = await PreflightAsync(termId, actorDepartmentId, request.OfferingIds, cancellationToken);
            if (!preflight.CanSolve)
            {
                throw new InvalidOperationException(string.Join(" ", preflight.Issues.Select(i => i.Message)));
            }

            // Sweep #19: solver girdisini de bölüm-bazlı filtrele. Mehmet (CENG) solve çağırsa
            // EE/INS açılan dersleri scenario'ya GİRMEZ — gereksiz CPU + cross-dept atama riski yok.
            // offering-subset: request.OfferingIds verilirse yalnız seçilen dersler solve'a girer
            // (dept filtresi yine korunur, subset sadece daraltır; preflight ile AYNI küme).
            var offerings = await GetSemesterOfferingsQuery(termId, actorDepartmentId, request.OfferingIds).ToListAsync(cancellationToken);
            var rooms = await _context.Rooms.OrderBy(r => r.Code).ToListAsync(cancellationToken);
            var timeSlots = await _context.TimeSlots.OrderBy(t => t.DayOfWeek).ThenBy(t => t.SlotOrder).ToListAsync(cancellationToken);
            var settings = await GetConstraintSettingAsync(semester.Id, cancellationToken);
            var constraints = await GetActiveConstraintWeightsAsync(cancellationToken);
            var availability = await GetAvailabilityMapAsync(semester.Id, cancellationToken);
            var conflictPairs = await _context.SpecialConflictRequests
                .Where(x => x.SemesterId == semester.Id && x.IsActive)
                .Select(x => new ConflictPair(x.SourceOfferingId, x.TargetOfferingId))
                .ToListAsync(cancellationToken);

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var solution = TrySolveWithOrTools(offerings, rooms, timeSlots, settings, constraints, availability, conflictPairs);
            if (!solution.IsFeasible)
            {
                solution = TrySolveGreedy(offerings, rooms, timeSlots, settings, constraints, availability, conflictPairs);
            }
            stopwatch.Stop();

            if (!solution.IsFeasible)
            {
                throw new InvalidOperationException(string.Join(" ", solution.Messages));
            }

            if (request.OverwriteExistingDraft)
            {
                await ArchiveDraftSchedulesAsync(semester.Id, cancellationToken);
            }

            var schedule = new Schedule
            {
                SemesterId = semester.Id,
                Status = request.PublishAfterSolve ? ScheduleStatus.Published : ScheduleStatus.Draft,
                IsFeasible = true,
                HardViolations = 0,
                SoftScore = -solution.TotalPenalty,
                SolveDuration = stopwatch.Elapsed.TotalSeconds,
                PublishedAt = request.PublishAfterSolve ? DateTime.UtcNow : null,
                CreatedByUserId = actorUserId,  // Idempotency lookup için gerekli
                Name = string.IsNullOrWhiteSpace(request.Name) ? null : request.Name.Trim()
            };

            // TXN-SCHED: schedule + entries + violations + arşivleme + activity-log tek atomik birim.
            // Aralarda hata/iptal olursa entry'siz Schedule, violation'sız entry veya yarı-arşivlenmiş
            // published çizelge kalmasın. InMemory test provider transaction desteklemediğinden
            // InstructorRepository.cs:60 desenini izleyerek IsRelational() guard kullanılır (transaction==null).
            // İdempotency lookup ve OverwriteExistingDraft (ArchiveDraftSchedulesAsync) bu bloğun ÖNCESİNDE,
            // BuildSummaryAsync ise commit SONRASINDA çağrılır.
            var transaction = _context.Database.IsRelational()
                ? await _context.Database.BeginTransactionAsync(cancellationToken)
                : null;
            try
            {
                _context.Schedules.Add(schedule);
                await _context.SaveChangesAsync(cancellationToken);

                var entries = solution.Assignments
                    .SelectMany(a => a.TimeSlots.Select(ts => new ScheduleEntry
                    {
                        ScheduleId = schedule.Id,
                        OfferingId = a.Offering.Id,
                        RoomId = a.Room.Id,
                        TimeSlotId = ts.Id,
                        SessionNumber = a.SessionNumber,
                        IsManualEdit = false
                    }))
                    .ToList();

                _context.ScheduleEntries.AddRange(entries);
                await _context.SaveChangesAsync(cancellationToken);

                await RebuildViolationsAsync(schedule.Id, constraints, settings, cancellationToken);

                if (request.PublishAfterSolve)
                {
                    await ArchiveOtherPublishedSchedulesAsync(schedule.Id, semester.Id, cancellationToken);
                }

                await _activityLogService.LogAsync(
                    request.PublishAfterSolve ? "schedule-published" : "schedule-solved",
                    "Schedule",
                    $"Schedule #{schedule.Id} generated for semester {semester.Name}.",
                    actorUserId,
                    actorDepartmentId);

                if (transaction != null) await transaction.CommitAsync(cancellationToken);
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

            return await BuildSummaryAsync(schedule.Id, cancellationToken);
        }

        public async Task<ScheduleSummaryModel?> GetStatusAsync(int? semesterId, CancellationToken cancellationToken = default)
        {
            var schedule = await GetLatestScheduleAsync(semesterId, cancellationToken);
            return schedule == null ? null : await BuildSummaryAsync(schedule.Id, cancellationToken);
        }

        public async Task<ScheduleSummaryModel> SaveDraftAsync(int? semesterId, string? actorUserId, int? actorDepartmentId, CancellationToken cancellationToken = default)
        {
            var semester = await ResolveSemesterAsync(semesterId, cancellationToken);
            var existingDraft = await _context.Schedules
                .Where(s => s.SemesterId == semester.Id && s.Status == ScheduleStatus.Draft)
                .OrderByDescending(s => s.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (existingDraft != null)
            {
                return await BuildSummaryAsync(existingDraft.Id, cancellationToken);
            }

            var source = await _context.Schedules
                .Where(s => s.SemesterId == semester.Id && s.Status == ScheduleStatus.Published)
                .OrderByDescending(s => s.PublishedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (source == null)
            {
                throw new InvalidOperationException("Taslağa kopyalanacak yayınlanmış bir çizelge bulunamadı.");
            }

            var draft = new Schedule
            {
                SemesterId = semester.Id,
                Status = ScheduleStatus.Draft,
                IsFeasible = source.IsFeasible,
                HardViolations = source.HardViolations,
                SoftScore = source.SoftScore,
                SolveDuration = source.SolveDuration
            };

            _context.Schedules.Add(draft);
            await _context.SaveChangesAsync(cancellationToken);

            var sourceEntries = await _context.ScheduleEntries
                .Where(e => e.ScheduleId == source.Id)
                .ToListAsync(cancellationToken);

            var clonedEntries = sourceEntries.Select(e => new ScheduleEntry
            {
                ScheduleId = draft.Id,
                OfferingId = e.OfferingId,
                RoomId = e.RoomId,
                TimeSlotId = e.TimeSlotId,
                SessionNumber = e.SessionNumber,
                IsManualEdit = e.IsManualEdit
            }).ToList();

            _context.ScheduleEntries.AddRange(clonedEntries);
            await _context.SaveChangesAsync(cancellationToken);
            await RebuildViolationsAsync(draft.Id, await GetActiveConstraintWeightsAsync(cancellationToken), await GetConstraintSettingAsync(semester.Id, cancellationToken), cancellationToken);

            await _activityLogService.LogAsync("schedule-draft", "Schedule", $"Draft schedule #{draft.Id} created from published schedule #{source.Id}.", actorUserId, actorDepartmentId);
            return await BuildSummaryAsync(draft.Id, cancellationToken);
        }

        public async Task<ScheduleSummaryModel> PublishAsync(int? scheduleId, int? semesterId, string? actorUserId, int? actorDepartmentId, CancellationToken cancellationToken = default)
        {
            Schedule? schedule;
            if (scheduleId.HasValue)
            {
                schedule = await _context.Schedules.FirstOrDefaultAsync(s => s.Id == scheduleId.Value, cancellationToken);
            }
            else
            {
                var semester = await ResolveSemesterAsync(semesterId, cancellationToken);
                schedule = await _context.Schedules
                    .Where(s => s.SemesterId == semester.Id && s.Status == ScheduleStatus.Draft)
                    .OrderByDescending(s => s.CreatedAt)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            if (schedule == null)
            {
                throw new KeyNotFoundException("Taslak çizelge bulunamadı.");
            }

            schedule.Status = ScheduleStatus.Published;
            schedule.PublishedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(cancellationToken);
            await ArchiveOtherPublishedSchedulesAsync(schedule.Id, schedule.SemesterId, cancellationToken);

            await _activityLogService.LogAsync("schedule-published", "Schedule", $"Schedule #{schedule.Id} published.", actorUserId, actorDepartmentId);
            return await BuildSummaryAsync(schedule.Id, cancellationToken);
        }

        // scheduleId verilirse o belirli çizelge gösterilir (isimden seçim); yoksa en son çizelge.
        public async Task<ScheduleViewModel> GetByGroupAsync(int groupId, int? semesterId, int? scheduleId = null, CancellationToken cancellationToken = default)
        {
            var schedule = await RequireScheduleAsync(semesterId, scheduleId, cancellationToken);
            return await BuildViewAsync(schedule, "group", groupId, x => x.Offering.StudentGroupId == groupId, cancellationToken);
        }

        public async Task<ScheduleViewModel> GetByInstructorAsync(int instructorId, int? semesterId, int? scheduleId = null, CancellationToken cancellationToken = default)
        {
            var schedule = await RequireScheduleAsync(semesterId, scheduleId, cancellationToken);
            return await BuildViewAsync(schedule, "instructor", instructorId, x => x.Offering.InstructorId == instructorId, cancellationToken);
        }

        public async Task<ScheduleViewModel> GetByRoomAsync(int roomId, int? semesterId, int? scheduleId = null, CancellationToken cancellationToken = default)
        {
            var schedule = await RequireScheduleAsync(semesterId, scheduleId, cancellationToken);
            return await BuildViewAsync(schedule, "room", roomId, x => x.RoomId == roomId, cancellationToken);
        }

        // Filtresiz genel görünüm. scheduleId verilirse o çizelge; yoksa en son (arşivlenmemiş) çizelge.
        public async Task<ScheduleViewModel> GetFullAsync(int? semesterId, int? scheduleId = null, CancellationToken cancellationToken = default)
        {
            var schedule = await RequireScheduleAsync(semesterId, scheduleId, cancellationToken);
            return await BuildViewAsync(schedule, "all", 0, _ => true, cancellationToken);
        }

        // Bölüm bazlı görünüm: bir bölümün TÜM çizelgesi (tüm grupları/dersleri birlikte).
        // Dersin sahibi bölüme göre filtreler (Offering.Course.DepartmentId) — solver kapsamıyla tutarlı.
        public async Task<ScheduleViewModel> GetByDepartmentAsync(int departmentId, int? semesterId, int? scheduleId = null, CancellationToken cancellationToken = default)
        {
            var schedule = await RequireScheduleAsync(semesterId, scheduleId, cancellationToken);
            return await BuildViewAsync(schedule, "department", departmentId, x => x.Offering.Course.DepartmentId == departmentId, cancellationToken);
        }

        // Kayıtlı çizelgeleri (arşivlenmiş dahil) isim+tarih ile listeler → kullanıcı isminden seçebilsin.
        // En yeni en üstte. semesterId verilirse o döneme kısıtlanır; yoksa tümü.
        public async Task<IReadOnlyCollection<ScheduleListItemModel>> ListSchedulesAsync(int? semesterId, CancellationToken cancellationToken = default)
        {
            var query = _context.Schedules.AsQueryable();
            if (semesterId.HasValue)
            {
                query = query.Where(s => s.SemesterId == semesterId.Value);
            }
            return await query
                .OrderByDescending(s => s.CreatedAt)
                .ThenByDescending(s => s.Id)
                .Select(s => new ScheduleListItemModel
                {
                    ScheduleId = s.Id,
                    Name = s.Name,
                    Status = s.Status.ToString().ToLowerInvariant(),
                    CreatedAt = s.CreatedAt,
                    PublishedAt = s.PublishedAt,
                    EntryCount = s.Entries.Count,
                    IsFeasible = s.IsFeasible,
                    HardViolations = s.HardViolations
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<ValidateMoveResultModel> ValidateMoveAsync(ValidateMoveRequestModel request, CancellationToken cancellationToken = default)
        {
            var (violations, warnings) = await ValidateMoveInternalAsync(request, cancellationToken);
            return new ValidateMoveResultModel
            {
                IsValid = violations.Count == 0,  // warnings IsValid'i etkilemez → taşımayı engellemez
                Violations = violations,
                Warnings = warnings
            };
        }

        public async Task<ScheduleSummaryModel> MoveAsync(ValidateMoveRequestModel request, string? actorUserId, int? actorDepartmentId, CancellationToken cancellationToken = default)
        {
            // Yalnızca SERT ihlaller (oda/hoca/grup çakışması vb.) taşımayı durdurur; uyarılar (öğle arası
            // gibi yumuşak tercihler) taşımayı engellemez — çözücüyle tutarlı ("izin ver ama uyar").
            var (violations, _) = await ValidateMoveInternalAsync(request, cancellationToken);
            if (violations.Count != 0)
            {
                throw new InvalidOperationException(string.Join(" ", violations));
            }

            var targetEntries = await GetSessionEntriesAsync(request.ScheduleId, request.EntryId, cancellationToken);
            var targetSlots = await BuildConsecutiveBlockAsync(request.NewTimeSlotId, targetEntries.Count, cancellationToken);

            for (var i = 0; i < targetEntries.Count; i++)
            {
                targetEntries[i].TimeSlotId = targetSlots[i].Id;
                targetEntries[i].RoomId = request.NewRoomId;
                targetEntries[i].IsManualEdit = true;
            }

            await _context.SaveChangesAsync(cancellationToken);

            var schedule = await _context.Schedules.FirstAsync(s => s.Id == request.ScheduleId, cancellationToken);
            var constraints = await GetActiveConstraintWeightsAsync(cancellationToken);
            var settings = await GetConstraintSettingAsync(schedule.SemesterId, cancellationToken);
            await RebuildViolationsAsync(schedule.Id, constraints, settings, cancellationToken);

            await _activityLogService.LogAsync("schedule-move", "ScheduleEntry", $"Session starting from entry #{request.EntryId} moved in schedule #{request.ScheduleId}.", actorUserId, actorDepartmentId);
            return await BuildSummaryAsync(schedule.Id, cancellationToken);
        }

        public async Task<IReadOnlyCollection<Violation>> GetViolationsAsync(int? scheduleId, int? semesterId, CancellationToken cancellationToken = default)
        {
            var schedule = scheduleId.HasValue
                ? await _context.Schedules.FirstOrDefaultAsync(s => s.Id == scheduleId.Value, cancellationToken)
                : await GetLatestScheduleAsync(semesterId, cancellationToken);

            if (schedule == null)
            {
                return Array.Empty<Violation>();
            }

            return await _context.Violations
                .Include(v => v.Constraint)
                .Where(v => v.ScheduleId == schedule.Id)
                .OrderByDescending(v => v.Type)
                .ThenByDescending(v => v.Penalty)
                .ToListAsync(cancellationToken);
        }

        public async Task<ViolationSummaryModel> GetViolationSummaryAsync(int? scheduleId, int? semesterId, CancellationToken cancellationToken = default)
        {
            var violations = await GetViolationsAsync(scheduleId, semesterId, cancellationToken);
            var grouped = violations
                .GroupBy(v => v.Constraint.Name)
                .OrderByDescending(g => g.Count())
                .FirstOrDefault();

            return new ViolationSummaryModel
            {
                ScheduleId = violations.FirstOrDefault()?.ScheduleId ?? scheduleId ?? 0,
                HardCount = violations.Count(v => v.Type == ConstraintType.Hard),
                SoftCount = violations.Count(v => v.Type == ConstraintType.Soft),
                SoftScore = -violations.Where(v => v.Type == ConstraintType.Soft).Sum(v => v.Penalty),
                TopConstraint = grouped?.Key ?? string.Empty
            };
        }

        public async Task<byte[]> ExportScheduleExcelAsync(int? scheduleId, int? semesterId, string viewType, int? filterId, CancellationToken cancellationToken = default)
        {
            var view = await ResolveViewForExportAsync(scheduleId, semesterId, viewType, filterId, cancellationToken);
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Schedule");
            var headers = new[] { "Day", "Start", "End", "CourseCode", "CourseName", "Instructor", "Room", "Group", "Session", "ManualEdit" };
            for (var i = 0; i < headers.Length; i++)
            {
                sheet.Cell(1, i + 1).Value = headers[i];
            }

            var rowIndex = 2;
            foreach (var item in view.Items.OrderBy(i => i.DayOfWeek).ThenBy(i => i.StartTime).ThenBy(i => i.RoomCode))
            {
                sheet.Cell(rowIndex, 1).Value = item.DayOfWeek.ToString();
                sheet.Cell(rowIndex, 2).Value = item.StartTime.ToString(@"hh\:mm");
                sheet.Cell(rowIndex, 3).Value = item.EndTime.ToString(@"hh\:mm");
                sheet.Cell(rowIndex, 4).Value = item.CourseCode;
                sheet.Cell(rowIndex, 5).Value = item.CourseName;
                sheet.Cell(rowIndex, 6).Value = item.InstructorName;
                sheet.Cell(rowIndex, 7).Value = item.RoomCode;
                sheet.Cell(rowIndex, 8).Value = item.StudentGroupCode;
                sheet.Cell(rowIndex, 9).Value = item.SessionNumber;
                sheet.Cell(rowIndex, 10).Value = item.IsManualEdit ? "Yes" : "No";
                rowIndex++;
            }

            sheet.Columns().AdjustToContents();
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        public async Task<byte[]> ExportSchedulePdfAsync(int? scheduleId, int? semesterId, string viewType, int? filterId, CancellationToken cancellationToken = default)
        {
            var view = await ResolveViewForExportAsync(scheduleId, semesterId, viewType, filterId, cancellationToken);
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(24);
                    page.Size(PageSizes.A4.Landscape());
                    page.Header().Text($"Schedule Export - {view.ViewType} #{view.FilterId}").FontSize(18).Bold();
                    page.Content().Column(column =>
                    {
                        column.Spacing(8);
                        foreach (var item in view.Items.OrderBy(i => i.DayOfWeek).ThenBy(i => i.StartTime))
                        {
                            column.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingBottom(4).Text(
                                $"{item.DayOfWeek} {item.StartTime:hh\\:mm}-{item.EndTime:hh\\:mm} | {item.CourseCode} {item.CourseName} | {item.InstructorName} | {item.RoomCode} | {item.StudentGroupCode}");
                        }
                    });
                });
            });

            return document.GeneratePdf();
        }

        private async Task<ScheduleViewModel> ResolveViewForExportAsync(int? scheduleId, int? semesterId, string viewType, int? filterId, CancellationToken cancellationToken)
        {
            if (filterId.HasValue)
            {
                return viewType?.ToLowerInvariant() switch
                {
                    "room" => await GetByRoomAsync(filterId.Value, semesterId, scheduleId, cancellationToken),
                    "instructor" => await GetByInstructorAsync(filterId.Value, semesterId, scheduleId, cancellationToken),
                    _ => await GetByGroupAsync(filterId.Value, semesterId, scheduleId, cancellationToken)
                };
            }

            var schedule = scheduleId.HasValue
                ? await _context.Schedules.FirstOrDefaultAsync(s => s.Id == scheduleId.Value, cancellationToken)
                : await RequireScheduleAsync(semesterId, null, cancellationToken);

            if (schedule == null)
            {
                throw new KeyNotFoundException("Çizelge bulunamadı.");
            }

            return await BuildViewAsync(schedule, viewType, 0, _ => true, cancellationToken);
        }

        private async Task<ScheduleViewModel> BuildViewAsync(Schedule schedule, string viewType, int filterId, Func<ScheduleEntry, bool> predicate, CancellationToken cancellationToken)
        {
            var items = await _context.ScheduleEntries
                .Include(e => e.Room)
                .Include(e => e.TimeSlot)
                .Include(e => e.Offering).ThenInclude(o => o.Course)
                .Include(e => e.Offering).ThenInclude(o => o.Instructor)
                .Include(e => e.Offering).ThenInclude(o => o.StudentGroup)
                .Where(e => e.ScheduleId == schedule.Id)
                .ToListAsync(cancellationToken);

            return new ScheduleViewModel
            {
                ScheduleId = schedule.Id,
                SemesterId = schedule.SemesterId,
                Name = schedule.Name,
                Status = schedule.Status.ToString().ToLowerInvariant(),
                IsFeasible = schedule.IsFeasible,
                ViewType = viewType,
                FilterId = filterId,
                Items = items
                    .Where(predicate)
                    .OrderBy(e => e.TimeSlot.DayOfWeek)
                    .ThenBy(e => e.TimeSlot.StartTime)
                    .Select(e => new ScheduleCellModel
                    {
                        EntryId = e.Id,
                        SessionNumber = e.SessionNumber,
                        OfferingId = e.OfferingId,
                        TimeSlotId = e.TimeSlotId,
                        RoomId = e.RoomId,
                        InstructorId = e.Offering.InstructorId,
                        StudentGroupId = e.Offering.StudentGroupId,
                        CourseCode = e.Offering.Course.Code,
                        CourseName = e.Offering.Course.Name,
                        InstructorName = e.Offering.Instructor.FullName,
                        RoomCode = e.Room.Code,
                        StudentGroupCode = e.Offering.StudentGroup.Code,
                        DayOfWeek = e.TimeSlot.DayOfWeek,
                        StartTime = e.TimeSlot.StartTime,
                        EndTime = e.TimeSlot.EndTime,
                        IsManualEdit = e.IsManualEdit
                    })
                    .ToList()
            };
        }

        // Dönüş: (Violations = taşımayı ENGELLEYEN sert ihlaller, Warnings = engellemeyen uyarılar).
        // Mesaj metinleri sabit İngilizce anahtarlardır; frontend bunları i18n ile yerelleştirir.
        private async Task<(List<string> Violations, List<string> Warnings)> ValidateMoveInternalAsync(ValidateMoveRequestModel request, CancellationToken cancellationToken)
        {
            var targetEntries = await GetSessionEntriesAsync(request.ScheduleId, request.EntryId, cancellationToken);
            var schedule = await _context.Schedules.FirstOrDefaultAsync(s => s.Id == request.ScheduleId, cancellationToken)
                ?? throw new KeyNotFoundException("Çizelge bulunamadı.");

            if (schedule.Status != ScheduleStatus.Draft)
            {
                return (new List<string> { "Only draft schedules can be edited." }, new List<string>());
            }

            var offering = await _context.Offerings
                .Include(o => o.Course)
                .Include(o => o.Instructor)
                .Include(o => o.StudentGroup)
                .FirstAsync(o => o.Id == targetEntries[0].OfferingId, cancellationToken);

            var room = await _context.Rooms.FirstOrDefaultAsync(r => r.Id == request.NewRoomId, cancellationToken);
            if (room == null)
            {
                return (new List<string> { "Target room was not found." }, new List<string>());
            }

            var slotBlock = await BuildConsecutiveBlockAsync(request.NewTimeSlotId, targetEntries.Count, cancellationToken);
            var messages = new List<string>();

            if (room.RoomType != offering.RequiredRoomType)
            {
                messages.Add("Room type does not match offering requirement.");
            }

            if (room.Capacity < offering.StudentGroup.StudentCount)
            {
                messages.Add("Room capacity is lower than student group size.");
            }

            var availability = await GetAvailabilityMapAsync(schedule.SemesterId, cancellationToken);
            if (availability.Unavailable.TryGetValue(offering.InstructorId, out var unavailableSlots) && slotBlock.Any(s => unavailableSlots.Contains(s.Id)))
            {
                messages.Add("Instructor is unavailable for one or more selected time slots.");
            }

            var targetIds = targetEntries.Select(te => te.Id).ToList();
            var otherEntries = await _context.ScheduleEntries
                .Include(e => e.Offering)
                .Where(e => e.ScheduleId == request.ScheduleId && !targetIds.Contains(e.Id))
                .ToListAsync(cancellationToken);

            foreach (var slot in slotBlock)
            {
                if (otherEntries.Any(e => e.RoomId == request.NewRoomId && e.TimeSlotId == slot.Id))
                {
                    messages.Add("Room conflict detected.");
                }

                if (otherEntries.Any(e => e.Offering.InstructorId == offering.InstructorId && e.TimeSlotId == slot.Id))
                {
                    messages.Add("Instructor conflict detected.");
                }

                if (otherEntries.Any(e => e.Offering.StudentGroupId == offering.StudentGroupId && e.TimeSlotId == slot.Id))
                {
                    messages.Add("Student group conflict detected.");
                }
            }

            var conflictPairs = await _context.SpecialConflictRequests
                .Where(x => x.SemesterId == schedule.SemesterId && x.IsActive && (x.SourceOfferingId == offering.Id || x.TargetOfferingId == offering.Id))
                .Select(x => new ConflictPair(x.SourceOfferingId, x.TargetOfferingId))
                .ToListAsync(cancellationToken);

            foreach (var pair in conflictPairs)
            {
                var otherOfferingId = pair.SourceOfferingId == offering.Id ? pair.TargetOfferingId : pair.SourceOfferingId;
                if (otherEntries.Any(e => e.OfferingId == otherOfferingId && slotBlock.Any(s => s.Id == e.TimeSlotId)))
                {
                    messages.Add("Special conflict request would be violated.");
                }
            }

            // Öğle arası YUMUŞAK bir tercihtir (çözücü de yalnızca ceza uygular, yasaklamaz).
            // Bu yüzden taşımayı engellemez; uyarı olarak döner ("izin ver ama uyar").
            var warnings = new List<string>();
            var settings = await GetConstraintSettingAsync(schedule.SemesterId, cancellationToken);
            if (settings.LunchBreakStart.HasValue && settings.LunchBreakEnd.HasValue)
            {
                if (slotBlock.Any(s => s.StartTime < settings.LunchBreakEnd.Value && settings.LunchBreakStart.Value < s.EndTime))
                {
                    warnings.Add("Selected move overlaps configured lunch break.");
                }
            }

            return (messages.Distinct().ToList(), warnings);
        }

        private async Task<List<ScheduleEntry>> GetSessionEntriesAsync(int scheduleId, int entryId, CancellationToken cancellationToken)
        {
            var anchor = await _context.ScheduleEntries
                .Include(e => e.TimeSlot)
                .FirstOrDefaultAsync(e => e.Id == entryId && e.ScheduleId == scheduleId, cancellationToken)
                ?? throw new KeyNotFoundException("Çizelge kaydı bulunamadı.");

            return await _context.ScheduleEntries
                .Include(e => e.TimeSlot)
                .Where(e => e.ScheduleId == scheduleId && e.OfferingId == anchor.OfferingId && e.SessionNumber == anchor.SessionNumber)
                .OrderBy(e => e.TimeSlot.SlotOrder)
                .ToListAsync(cancellationToken);
        }

        private async Task<List<TimeSlot>> BuildConsecutiveBlockAsync(int startTimeSlotId, int duration, CancellationToken cancellationToken)
        {
            var start = await _context.TimeSlots.FirstOrDefaultAsync(t => t.Id == startTimeSlotId, cancellationToken)
                ?? throw new KeyNotFoundException("Zaman dilimi bulunamadı.");

            var sameDaySlots = await _context.TimeSlots
                .Where(t => t.DayOfWeek == start.DayOfWeek)
                .OrderBy(t => t.SlotOrder)
                .ToListAsync(cancellationToken);

            var block = sameDaySlots
                .Where(t => t.SlotOrder >= start.SlotOrder)
                .Take(duration)
                .ToList();

            var consecutive = block.Count == duration && block.Select((slot, index) => slot.SlotOrder == start.SlotOrder + index).All(x => x);
            if (!consecutive)
            {
                throw new InvalidOperationException("Hedef zaman dilimi yeterli ardışık bloğa sahip değil.");
            }

            return block;
        }

        private async Task<ScheduleSummaryModel> BuildSummaryAsync(int scheduleId, CancellationToken cancellationToken)
        {
            var schedule = await _context.Schedules.FirstAsync(s => s.Id == scheduleId, cancellationToken);
            var entryCount = await _context.ScheduleEntries.CountAsync(e => e.ScheduleId == scheduleId, cancellationToken);
            var violations = await _context.Violations.Where(v => v.ScheduleId == scheduleId).ToListAsync(cancellationToken);

            schedule.HardViolations = violations.Count(v => v.Type == ConstraintType.Hard);
            schedule.SoftScore = -violations.Where(v => v.Type == ConstraintType.Soft).Sum(v => v.Penalty);
            // BUG #4: IsFeasible solver tarafından init aşamasında "true" olarak hardcode ediliyor,
            // ama RebuildViolationsAsync sonrası 10+ Hard ihlal sayılabiliyor. Tek doğru tanım:
            // hard violation == 0. Hem summary hem schedule view aynı değeri kullansın.
            schedule.IsFeasible = schedule.HardViolations == 0;
            await _context.SaveChangesAsync(cancellationToken);

            return new ScheduleSummaryModel
            {
                ScheduleId = schedule.Id,
                SemesterId = schedule.SemesterId,
                Name = schedule.Name,
                Status = schedule.Status.ToString().ToLowerInvariant(),
                HardViolations = schedule.HardViolations,
                SoftScore = schedule.SoftScore,
                SolveDuration = schedule.SolveDuration,
                IsFeasible = schedule.IsFeasible,
                EntryCount = entryCount,
                CreatedAt = schedule.CreatedAt,
                PublishedAt = schedule.PublishedAt
            };
        }

        public async Task DeleteScheduleAsync(int scheduleId, string? actorUserId, int? actorDepartmentId, CancellationToken cancellationToken = default)
        {
            var schedule = await _context.Schedules.FirstOrDefaultAsync(s => s.Id == scheduleId, cancellationToken)
                ?? throw new KeyNotFoundException("Çizelge bulunamadı.");
            schedule.IsDeleted = true; // soft-delete → global query filter listeden çıkarır
            await _context.SaveChangesAsync(cancellationToken);
            await _activityLogService.LogAsync("schedule-deleted", "Schedule", $"Schedule #{scheduleId} deleted.", actorUserId, actorDepartmentId);
        }

        private async Task<Schedule?> GetLatestScheduleAsync(int? semesterId, CancellationToken cancellationToken)
        {
            // "Yeni yapılan çizelge en üstte": görüntüleme/durum sorguları HER ZAMAN en son OLUŞTURULAN
            // (arşivlenmemiş) çizelgeyi döndürür. Eski sıralama önce Published'ı seçtiğinden, yeni üretilen
            // bir Draft eski bir Published'ın arkasında kalıyor ve "oluşturulan çizelge görünmüyordu".
            //
            // Ayrıca semesterId verilmediğinde dönem filtresi UYGULANMAZ: Schedule (legacy Semester FK) ile
            // Offering/TimeSlot (AcademicTerm FK) arasındaki dönem ikiliği yüzünden, "aktif Semester" çözümü
            // çizelgenin gerçek dönemiyle uyuşmayıp yeni üretilen çizelgeyi tamamen gizleyebiliyordu.
            // Açıkça bir semesterId verilirse (örn. dışa aktarım) sorgu yine o döneme kısıtlanır.
            var query = _context.Schedules.Where(s => s.Status != ScheduleStatus.Archived);
            if (semesterId.HasValue)
            {
                query = query.Where(s => s.SemesterId == semesterId.Value);
            }
            return await query
                .OrderByDescending(s => s.CreatedAt)
                .ThenByDescending(s => s.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }

        private async Task<Schedule> RequireScheduleAsync(int? semesterId, int? scheduleId, CancellationToken cancellationToken)
        {
            // Belirli bir çizelge istendiyse (isimden seçim) onu getir; yoksa en son (arşivlenmemiş) çizelge.
            if (scheduleId.HasValue)
            {
                return await _context.Schedules.FirstOrDefaultAsync(s => s.Id == scheduleId.Value, cancellationToken)
                    ?? throw new KeyNotFoundException("Çizelge bulunamadı.");
            }
            return await GetLatestScheduleAsync(semesterId, cancellationToken)
                ?? throw new KeyNotFoundException("Seçili dönem için çizelge bulunamadı.");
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

            return semester ?? throw new KeyNotFoundException("Dönem bulunamadı.");
        }

        // ─── TERM-01: Semester (legacy) / AcademicTerm dönem ikiliği köprüsü ───
        // Frontend "semesterId" olarak aslında AcademicTerm Id'sini gönderir; offering/timeslot
        // AcademicTerm-keyed, Schedule/ConstraintSetting/Availability ise legacy Semester-keyed'dir.
        // Tek dönemli seed'de ikisinin Id'si çakışır (1) ve aşağıdaki yollar bugünküyle birebir aynı
        // çalışır; ikinci bir dönemde ayrışınca artık "Semester not found" ile çökmez.

        // Offering/preflight sorguları için kullanılacak AcademicTerm Id'si.
        private async Task<int> ResolveTermIdAsync(int? termId, CancellationToken cancellationToken)
        {
            if (termId.HasValue) return termId.Value;
            var activeTerm = await _context.AcademicTerms
                .Where(t => t.IsActive)
                .Select(t => (int?)t.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (activeTerm.HasValue) return activeTerm.Value;
            // Geriye dönük: aktif legacy semester (eski davranış).
            return (await ResolveSemesterAsync(null, cancellationToken)).Id;
        }

        // Schedule.SemesterId (ve ayar/müsaitlik/conflict) için geçerli bir legacy Semester döndürür.
        // Aynı Id'li legacy varsa onu (seed/hizalı durum → AYNI davranış); yoksa AcademicTerm'den ada
        // göre bulur, yoksa türetip oluşturur (yeni dönem). Böylece çizelge daima yazılabilir.
        private async Task<Semester> ResolveOrCreateLegacySemesterAsync(int termId, CancellationToken cancellationToken)
        {
            var byId = await _context.Semesters.FirstOrDefaultAsync(s => s.Id == termId, cancellationToken);
            if (byId != null) return byId;

            var term = await _context.AcademicTerms.FirstOrDefaultAsync(t => t.Id == termId, cancellationToken);
            if (term != null)
            {
                var byName = await _context.Semesters.FirstOrDefaultAsync(s => s.Name == term.Name, cancellationToken);
                if (byName != null) return byName;

                var created = new Semester
                {
                    Name = term.Name,
                    Year = term.StartDate.Year,
                    Period = term.SemesterType,
                    IsActive = false,
                    StartDate = term.StartDate.ToDateTime(TimeOnly.MinValue),
                    EndDate = term.EndDate.ToDateTime(TimeOnly.MinValue),
                    UniversityId = term.UniversityId
                };
                _context.Semesters.Add(created);
                await _context.SaveChangesAsync(cancellationToken);
                return created;
            }

            return await _context.Semesters.FirstOrDefaultAsync(s => s.IsActive, cancellationToken)
                ?? throw new KeyNotFoundException("Dönem bulunamadı.");
        }

        // Sweep #19: departmentId verilirse Course.DepartmentId üzerinden filtreler.
        // Root/SuperAdmin (cross-dept scope) için null geçilir → tüm üniversite kapsamı.
        // offeringIds (opsiyonel): null/boş → tüm dönem; dolu → yalnız seçilen offering'ler.
        private IQueryable<Offering> GetSemesterOfferingsQuery(int semesterId, int? departmentId = null, IEnumerable<int>? offeringIds = null)
        {
            var query = _context.Offerings
                .Include(o => o.Course).ThenInclude(c => c.Department)
                .Include(o => o.Instructor).ThenInclude(i => i.Department)
                .Include(o => o.StudentGroup).ThenInclude(g => g.Department)
                .Where(o => o.TermId == semesterId);
            if (departmentId.HasValue)
            {
                query = query.Where(o => o.Course.DepartmentId == departmentId.Value);
            }
            // Offering-subset dept .Where'den SONRA uygulanır: subset yalnızca DARALTIR.
            // Yabancı bölüm id'si gönderilse bile yukarıdaki dept filtresi onu zaten elemiştir.
            if (offeringIds != null)
            {
                var idSet = offeringIds.ToList();
                if (idSet.Count > 0)
                {
                    query = query.Where(o => idSet.Contains(o.Id));
                }
            }
            return query;
        }

        private async Task<ConstraintSetting> GetConstraintSettingAsync(int semesterId, CancellationToken cancellationToken)
        {
            return await _context.ConstraintSettings.FirstOrDefaultAsync(x => x.SemesterId == semesterId, cancellationToken)
                ?? new ConstraintSetting
                {
                    SemesterId = semesterId,
                    MaxDailyHours = 8,
                    DefaultSolveTimeout = 120,
                    LunchBreakStart = new TimeSpan(12, 0, 0),
                    LunchBreakEnd = new TimeSpan(13, 0, 0)
                };
        }

        private async Task<Dictionary<string, (int Id, int Weight, ConstraintType Type)>> GetActiveConstraintWeightsAsync(CancellationToken cancellationToken)
        {
            return await _context.Constraints
                .Where(c => c.IsActive)
                .ToDictionaryAsync(c => c.Code, c => (c.Id, c.Weight, c.Type), cancellationToken);
        }

        private async Task<AvailabilitySnapshot> GetAvailabilityMapAsync(int semesterId, CancellationToken cancellationToken)
        {
            // DATASRC-UNIFIED: InstructorAvailabilities (SemesterId scoped) müsaitliğin TEK otoriter
            // kaynağıdır — UI yazma yolu (InstructorService.SetAvailabilityAsync), solver girdisi (burası)
            // ve ihlal-rebuild (RebuildViolationsAsync) hepsi aynı tablodan okur. Eski legacy
            // InstructorUnavailability/InstructorPreference kaynak çiftliği Sweep #21'de giderildi.
            var availabilities = await _context.InstructorAvailabilities
                .Where(x => x.SemesterId == semesterId)
                .ToListAsync(cancellationToken);

            return new AvailabilitySnapshot
            {
                Unavailable = availabilities
                    .Where(x => x.Status == AvailabilityStatus.Unavailable)
                    .GroupBy(x => x.InstructorId)
                    .ToDictionary(g => g.Key, g => g.Select(x => x.TimeSlotId).ToHashSet()),
                Preferred = availabilities
                    .Where(x => x.Status == AvailabilityStatus.Preferred)
                    .GroupBy(x => x.InstructorId)
                    .ToDictionary(g => g.Key, g => g.Select(x => x.TimeSlotId).ToHashSet())
            };
        }

        private List<PlacementOption> BuildPlacements(Offering offering, IReadOnlyCollection<Room> rooms, IReadOnlyCollection<TimeSlot> timeSlots, ConstraintSetting settings, IReadOnlyDictionary<string, (int Id, int Weight, ConstraintType Type)> constraints, AvailabilitySnapshot availability)
        {
            var compatibleRooms = rooms
                .Where(r => r.RoomType == offering.RequiredRoomType && r.Capacity >= offering.StudentGroup.StudentCount)
                .ToList();

            if (compatibleRooms.Count == 0)
            {
                return new List<PlacementOption>();
            }

            var result = new List<PlacementOption>();
            var timeSlotsByDay = timeSlots.GroupBy(t => t.DayOfWeek).ToDictionary(g => g.Key, g => g.OrderBy(t => t.SlotOrder).ToList());
            var lunchWeight = constraints.TryGetValue("EARLY_LATE_AVOID", out var earlyLateCon) ? earlyLateCon.Weight : 0;
            var preferenceWeight = constraints.TryGetValue("INSTRUCTOR_PREF", out var instrPrefCon) ? instrPrefCon.Weight : 0;
            var roomUtilWeight = constraints.TryGetValue("ROOM_UTILIZATION", out var roomUtilCon) ? roomUtilCon.Weight : 0;

            foreach (var daySlots in timeSlotsByDay.Values)
            {
                for (var startIndex = 0; startIndex <= daySlots.Count - offering.SessionDurationSlots; startIndex++)
                {
                    var block = daySlots.Skip(startIndex).Take(offering.SessionDurationSlots).ToList();
                    var consecutive = block.Select((slot, index) => slot.SlotOrder == block[0].SlotOrder + index).All(x => x);
                    if (!consecutive)
                    {
                        continue;
                    }

                    if (availability.Unavailable.TryGetValue(offering.InstructorId, out var unavailableSlots) && block.Any(slot => unavailableSlots.Contains(slot.Id)))
                    {
                        continue;
                    }

                    var penalty = 0;
                    if (settings.LunchBreakStart.HasValue && settings.LunchBreakEnd.HasValue && block.Any(slot => slot.StartTime < settings.LunchBreakEnd.Value && settings.LunchBreakStart.Value < slot.EndTime))
                    {
                        penalty += lunchWeight;
                    }

                    if (availability.Preferred.TryGetValue(offering.InstructorId, out var preferredSlots) && preferredSlots.Count > 0 && block.Any(slot => !preferredSlots.Contains(slot.Id)))
                    {
                        penalty += preferenceWeight;
                    }

                    foreach (var room in compatibleRooms)
                    {
                        var roomPenalty = penalty;
                        if (roomUtilWeight > 0 && offering.ExpectedEnrollment > 0 && room.Capacity > offering.ExpectedEnrollment * 2)
                        {
                            roomPenalty += roomUtilWeight;
                        }

                        result.Add(new PlacementOption
                        {
                            Offering = offering,
                            Room = room,
                            TimeSlots = block,
                            Penalty = roomPenalty
                        });
                    }
                }
            }

            return result;
        }

        private SolverResult TrySolveWithOrTools(IReadOnlyCollection<Offering> offerings, IReadOnlyCollection<Room> rooms, IReadOnlyCollection<TimeSlot> timeSlots, ConstraintSetting settings, IReadOnlyDictionary<string, (int Id, int Weight, ConstraintType Type)> constraints, AvailabilitySnapshot availability, IReadOnlyCollection<ConflictPair> conflictPairs)
        {
            var sessions = offerings
                .SelectMany(o => Enumerable.Range(1, o.WeeklySessionCount).Select(sessionNumber => new SessionInstance(o, sessionNumber)))
                .ToList();

            var placementsBySession = sessions.ToDictionary(s => s.Key, s => BuildPlacements(s.Offering, rooms, timeSlots, settings, constraints, availability));

            if (placementsBySession.Any(x => x.Value.Count == 0))
            {
                return SolverResult.Infeasible("En az bir oturum için uygun yerleştirme bulunamadı.");
            }

            var model = new CpModel();
            var variables = new Dictionary<string, BoolVar>();
            var terms = new List<LinearExpr>();

            foreach (var session in sessions)
            {
                var varsForSession = new List<BoolVar>();
                for (var index = 0; index < placementsBySession[session.Key].Count; index++)
                {
                    var variable = model.NewBoolVar($"{session.Key}_{index}");
                    variables[$"{session.Key}_{index}"] = variable;
                    varsForSession.Add(variable);
                    var penalty = placementsBySession[session.Key][index].Penalty;
                    if (penalty > 0)
                    {
                        terms.Add(variable * penalty);
                    }
                }

                model.Add(LinearExpr.Sum(varsForSession) == 1);
            }

            foreach (var room in rooms)
            {
                foreach (var slot in timeSlots)
                {
                    var vars = CollectAssignmentVars(sessions, placementsBySession, variables, p => p.Room.Id == room.Id && p.TimeSlots.Any(ts => ts.Id == slot.Id));
                    if (vars.Count > 1)
                    {
                        model.Add(LinearExpr.Sum(vars) <= 1);
                    }
                }
            }

            foreach (var instructorId in offerings.Select(o => o.InstructorId).Distinct())
            {
                foreach (var slot in timeSlots)
                {
                    var vars = CollectAssignmentVars(sessions, placementsBySession, variables, p => p.Offering.InstructorId == instructorId && p.TimeSlots.Any(ts => ts.Id == slot.Id));
                    if (vars.Count > 1)
                    {
                        model.Add(LinearExpr.Sum(vars) <= 1);
                    }
                }
            }

            foreach (var groupId in offerings.Select(o => o.StudentGroupId).Distinct())
            {
                foreach (var slot in timeSlots)
                {
                    var vars = CollectAssignmentVars(sessions, placementsBySession, variables, p => p.Offering.StudentGroupId == groupId && p.TimeSlots.Any(ts => ts.Id == slot.Id));
                    if (vars.Count > 1)
                    {
                        model.Add(LinearExpr.Sum(vars) <= 1);
                    }
                }
            }

            foreach (var pair in conflictPairs)
            {
                foreach (var slot in timeSlots)
                {
                    var vars = CollectAssignmentVars(sessions, placementsBySession, variables,
                        p => (p.Offering.Id == pair.SourceOfferingId || p.Offering.Id == pair.TargetOfferingId) && p.TimeSlots.Any(ts => ts.Id == slot.Id));
                    if (vars.Count > 1)
                    {
                        model.Add(LinearExpr.Sum(vars) <= 1);
                    }
                }
            }

            // ── SOFT: GROUP_DAY_SPREAD — bir grubun derslerini günlere dengeli yay (kümelenmeyi azalt) ──
            // Geri bildirim: program tüm dersleri 2 güne yığabiliyordu. Her (GRUP, gün) için o günkü
            // oturum sayısı "günlere eşit dağıtım" hedefini (tavan) aşarsa fazlalık GROUP_DAY_SPREAD
            // ağırlığıyla cezalandırılır → çözücü oturumları haftaya yaymayı yeğler. Yumuşak kısıt:
            // fizibiliteyi bozmaz, yalnız yerleşimi yönlendirir. Pasifse (dict'te yoksa) devre dışı kalır.
            // NOT: Bu GRUP eksenli; SESSION_SPREAD ise (ders eksenli: aynı dersin oturumları aynı gün)
            // ayrı bir kısıt/rapordur — ikisi bilinçli olarak ayrı kodlar.
            var spreadWeight = constraints.TryGetValue("GROUP_DAY_SPREAD", out var spreadCon) ? spreadCon.Weight : 0;
            if (spreadWeight > 0)
            {
                var distinctDays = timeSlots.Select(t => t.DayOfWeek).Distinct().ToList();
                foreach (var groupId in offerings.Select(o => o.StudentGroupId).Distinct())
                {
                    var groupSessionCount = sessions.Count(s => s.Offering.StudentGroupId == groupId);
                    if (groupSessionCount <= 1 || distinctDays.Count <= 1)
                    {
                        continue;
                    }
                    // Hedef: oturumları günlere eşit böl (tavan). Bunu aşan her oturum cezalı.
                    var target = (int)Math.Ceiling(groupSessionCount / (double)distinctDays.Count);
                    foreach (var day in distinctDays)
                    {
                        var dayVars = CollectAssignmentVars(sessions, placementsBySession, variables,
                            p => p.Offering.StudentGroupId == groupId && p.TimeSlots[0].DayOfWeek == day);
                        if (dayVars.Count <= target)
                        {
                            continue; // o günde hedefi aşmak mümkün değil → ceza değişkeni gereksiz
                        }
                        var excess = model.NewIntVar(0, dayVars.Count, $"spread_{groupId}_{(int)day}");
                        model.Add(LinearExpr.Sum(dayVars) - target <= excess);
                        terms.Add(excess * spreadWeight);
                    }
                }
            }

            if (terms.Count > 0)
            {
                model.Minimize(LinearExpr.Sum(terms));
            }

            var solver = new CpSolver
            {
                StringParameters = $"max_time_in_seconds:{Math.Max(10, settings.DefaultSolveTimeout)}"
            };
            var status = solver.Solve(model);

            if (status != CpSolverStatus.Optimal && status != CpSolverStatus.Feasible)
            {
                return SolverResult.Infeasible($"Çözücü {status} durumunu döndürdü.");
            }

            var assignments = new List<SessionAssignment>();
            foreach (var session in sessions)
            {
                for (var index = 0; index < placementsBySession[session.Key].Count; index++)
                {
                    var variable = variables[$"{session.Key}_{index}"];
                    if (solver.Value(variable) == 1)
                    {
                        var placement = placementsBySession[session.Key][index];
                        assignments.Add(new SessionAssignment(session.Offering, session.SessionNumber, placement.Room, placement.TimeSlots, placement.Penalty));
                        break;
                    }
                }
            }

            return SolverResult.Feasible(assignments);
        }

        private SolverResult TrySolveGreedy(IReadOnlyCollection<Offering> offerings, IReadOnlyCollection<Room> rooms, IReadOnlyCollection<TimeSlot> timeSlots, ConstraintSetting settings, IReadOnlyDictionary<string, (int Id, int Weight, ConstraintType Type)> constraints, AvailabilitySnapshot availability, IReadOnlyCollection<ConflictPair> conflictPairs)
        {
            var sessions = offerings
                .SelectMany(o => Enumerable.Range(1, o.WeeklySessionCount).Select(sessionNumber => new SessionInstance(o, sessionNumber)))
                .ToList();

            var placementsBySession = sessions.ToDictionary(
                s => s.Key,
                s => BuildPlacements(s.Offering, rooms, timeSlots, settings, constraints, availability)
                    .OrderBy(p => p.Penalty)
                    .ThenBy(p => p.TimeSlots.Min(ts => ts.DayOfWeek))
                    .ThenBy(p => p.TimeSlots.Min(ts => ts.StartTime))
                    .ToList());

            var assignments = new List<SessionAssignment>();
            var occupiedRooms = new HashSet<string>();
            var occupiedInstructors = new HashSet<string>();
            var occupiedGroups = new HashSet<string>();
            var occupiedSpecial = new HashSet<string>();

            foreach (var session in sessions.OrderBy(s => placementsBySession[s.Key].Count))
            {
                var placed = false;
                foreach (var placement in placementsBySession[session.Key])
                {
                    if (ViolatesGreedyState(session, placement, conflictPairs, occupiedRooms, occupiedInstructors, occupiedGroups, occupiedSpecial))
                    {
                        continue;
                    }

                    assignments.Add(new SessionAssignment(session.Offering, session.SessionNumber, placement.Room, placement.TimeSlots, placement.Penalty));
                    foreach (var slot in placement.TimeSlots)
                    {
                        occupiedRooms.Add($"{placement.Room.Id}:{slot.Id}");
                        occupiedInstructors.Add($"{session.Offering.InstructorId}:{slot.Id}");
                        occupiedGroups.Add($"{session.Offering.StudentGroupId}:{slot.Id}");
                        foreach (var pair in conflictPairs.Where(p => p.SourceOfferingId == session.Offering.Id || p.TargetOfferingId == session.Offering.Id))
                        {
                            var otherOfferingId = pair.SourceOfferingId == session.Offering.Id ? pair.TargetOfferingId : pair.SourceOfferingId;
                            occupiedSpecial.Add($"{Math.Min(session.Offering.Id, otherOfferingId)}:{Math.Max(session.Offering.Id, otherOfferingId)}:{slot.Id}");
                        }
                    }

                    placed = true;
                    break;
                }

                if (!placed)
                {
                    return SolverResult.Infeasible($"Açgözlü yöntem, {session.Offering.Course.Code} dersinin {session.SessionNumber}. oturumunu yerleştiremedi.");
                }
            }

            return SolverResult.Feasible(assignments);
        }

        private static bool ViolatesGreedyState(SessionInstance session, PlacementOption placement, IReadOnlyCollection<ConflictPair> conflictPairs, ISet<string> occupiedRooms, ISet<string> occupiedInstructors, ISet<string> occupiedGroups, ISet<string> occupiedSpecial)
        {
            foreach (var slot in placement.TimeSlots)
            {
                if (occupiedRooms.Contains($"{placement.Room.Id}:{slot.Id}") ||
                    occupiedInstructors.Contains($"{session.Offering.InstructorId}:{slot.Id}") ||
                    occupiedGroups.Contains($"{session.Offering.StudentGroupId}:{slot.Id}"))
                {
                    return true;
                }

                foreach (var pair in conflictPairs.Where(p => p.SourceOfferingId == session.Offering.Id || p.TargetOfferingId == session.Offering.Id))
                {
                    var otherOfferingId = pair.SourceOfferingId == session.Offering.Id ? pair.TargetOfferingId : pair.SourceOfferingId;
                    var key = $"{Math.Min(session.Offering.Id, otherOfferingId)}:{Math.Max(session.Offering.Id, otherOfferingId)}:{slot.Id}";
                    if (occupiedSpecial.Contains(key))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static List<BoolVar> CollectAssignmentVars(IEnumerable<SessionInstance> sessions, IReadOnlyDictionary<string, List<PlacementOption>> placementsBySession, IReadOnlyDictionary<string, BoolVar> variables, Func<PlacementOption, bool> predicate)
        {
            var list = new List<BoolVar>();
            foreach (var session in sessions)
            {
                for (var index = 0; index < placementsBySession[session.Key].Count; index++)
                {
                    if (predicate(placementsBySession[session.Key][index]))
                    {
                        list.Add(variables[$"{session.Key}_{index}"]);
                    }
                }
            }

            return list;
        }

        private async Task ArchiveDraftSchedulesAsync(int semesterId, CancellationToken cancellationToken)
        {
            var drafts = await _context.Schedules
                .Where(s => s.SemesterId == semesterId && s.Status == ScheduleStatus.Draft)
                .ToListAsync(cancellationToken);

            foreach (var item in drafts)
            {
                item.Status = ScheduleStatus.Archived;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        private async Task ArchiveOtherPublishedSchedulesAsync(int scheduleId, int semesterId, CancellationToken cancellationToken)
        {
            var others = await _context.Schedules
                .Where(s => s.SemesterId == semesterId && s.Id != scheduleId && s.Status == ScheduleStatus.Published)
                .ToListAsync(cancellationToken);

            foreach (var item in others)
            {
                item.Status = ScheduleStatus.Archived;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        private async Task RebuildViolationsAsync(int scheduleId, IReadOnlyDictionary<string, (int Id, int Weight, ConstraintType Type)> constraints, ConstraintSetting settings, CancellationToken cancellationToken)
        {
            var existing = await _context.Violations.Where(v => v.ScheduleId == scheduleId).ToListAsync(cancellationToken);
            if (existing.Count != 0)
            {
                _context.Violations.RemoveRange(existing);
                await _context.SaveChangesAsync(cancellationToken);
            }

            var schedule = await _context.Schedules.FindAsync(new object?[] { scheduleId }, cancellationToken);
            if (schedule == null) return;
            var semesterId = schedule.SemesterId;

            var entries = await _context.ScheduleEntries
                .Include(e => e.TimeSlot)
                .Include(e => e.Room)
                .Include(e => e.Offering).ThenInclude(o => o.Course)
                .Include(e => e.Offering).ThenInclude(o => o.Instructor)
                .Include(e => e.Offering).ThenInclude(o => o.StudentGroup)
                .Where(e => e.ScheduleId == scheduleId)
                .ToListAsync(cancellationToken);

            if (entries.Count == 0) return;

            // DATASRC-UNIFIED (Sweep #21 takip): UNAVAILABILITY/INSTRUCTOR_PREF ihlalleri artık solver
            // girdisiyle AYNI otoriter kaynaktan (InstructorAvailabilities, SemesterId scoped) üretilir —
            // GetAvailabilityMapAsync ile birebir aynı okuma. Böylece hoca portaldan müsaitliğini
            // güncellediğinde solver-feasible çizelge, rebuild'de stale legacy veriden ötürü yanlış
            // hard/soft ihlal almaz. Eski InstructorUnavailability/InstructorPreference (TermId scoped)
            // tablolarına UI hiç yazmıyordu (yalnız seed) — kaynak çiftliği giderildi, ID-scope kırılganlığı kalktı.
            var availabilityRows = await _context.InstructorAvailabilities
                .Where(x => x.SemesterId == semesterId)
                .ToListAsync(cancellationToken);

            var unavailableByInstructor = availabilityRows
                .Where(x => x.Status == AvailabilityStatus.Unavailable)
                .GroupBy(x => x.InstructorId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.TimeSlotId).ToHashSet());

            var preferredByInstructor = availabilityRows
                .Where(x => x.Status == AvailabilityStatus.Preferred)
                .GroupBy(x => x.InstructorId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.TimeSlotId).ToHashSet());

            var conflictPairs = await _context.SpecialConflictRequests
                .Where(x => x.SemesterId == semesterId && x.IsActive)
                .Select(x => new { x.SourceOfferingId, x.TargetOfferingId })
                .ToListAsync(cancellationToken);

            var violations = new List<Violation>();

            void AddViolation(string code, int? offeringId, string description)
            {
                if (!constraints.TryGetValue(code, out var c)) return;
                violations.Add(new Violation
                {
                    ScheduleId = scheduleId,
                    ConstraintId = c.Id,
                    OfferingId = offeringId,
                    Description = description,
                    Penalty = c.Weight,
                    Type = c.Type
                });
            }

            // ── HARD: ROOM_CLASH ──
            foreach (var group in entries.GroupBy(e => new { e.RoomId, e.TimeSlotId }).Where(g => g.Count() > 1))
                foreach (var entry in group)
                    AddViolation("ROOM_CLASH", entry.OfferingId, "Derslik çakışması: aynı derslik ve zaman dilimine birden fazla ders atanmış.");

            // ── HARD: INSTRUCTOR_CLASH ──
            foreach (var group in entries.GroupBy(e => new { e.Offering.InstructorId, e.TimeSlotId }).Where(g => g.Count() > 1))
                foreach (var entry in group)
                    AddViolation("INSTRUCTOR_CLASH", entry.OfferingId, "Öğretim elemanı çakışması: öğretim elemanı aynı anda birden fazla derse atanmış.");

            // ── HARD: GROUP_CLASH ──
            foreach (var group in entries.GroupBy(e => new { e.Offering.StudentGroupId, e.TimeSlotId }).Where(g => g.Count() > 1))
                foreach (var entry in group)
                    AddViolation("GROUP_CLASH", entry.OfferingId, "Grup çakışması: öğrenci grubu aynı anda birden fazla derse atanmış.");

            // ── HARD: ROOM_CAPACITY ──
            foreach (var entry in entries.Where(e => e.Room.Capacity < e.Offering.StudentGroup.StudentCount))
                AddViolation("ROOM_CAPACITY", entry.OfferingId, $"Derslik kapasitesi ({entry.Room.Capacity}), öğrenci grubu mevcudundan ({entry.Offering.StudentGroup.StudentCount}) az.");

            // ── HARD: ROOM_TYPE_MATCH ──
            foreach (var entry in entries.Where(e => e.Room.RoomType != e.Offering.RequiredRoomType))
                AddViolation("ROOM_TYPE_MATCH", entry.OfferingId, $"Derslik türü uyumsuz: ders {entry.Offering.RequiredRoomType} gerektiriyor, atanan derslik {entry.Room.RoomType}.");

            // ── HARD: SESSION_COMPLETE ──
            foreach (var group in entries.GroupBy(e => e.OfferingId))
            {
                var offering = group.First().Offering;
                var placed = group.Select(e => e.SessionNumber).Distinct().Count();
                if (placed < offering.WeeklySessionCount)
                    AddViolation("SESSION_COMPLETE", group.Key, $"Gerekli {offering.WeeklySessionCount} oturumdan yalnızca {placed} tanesi yerleştirildi.");
            }

            // ── HARD: UNAVAILABILITY ──
            foreach (var entry in entries)
            {
                if (unavailableByInstructor.TryGetValue(entry.Offering.InstructorId, out var unavSlots) && unavSlots.Contains(entry.TimeSlotId))
                    AddViolation("UNAVAILABILITY", entry.OfferingId, $"{entry.Offering.Instructor.LastName} öğretim elemanı, müsait olmadığını bildirdiği bir zaman dilimine atanmış.");
            }

            // ── HARD: MUTUAL_EXCLUSION ──
            if (conflictPairs.Count > 0)
            {
                var conflictOfferingIds = conflictPairs.SelectMany(p => new[] { p.SourceOfferingId, p.TargetOfferingId }).ToHashSet();
                var conflictEntries = entries.Where(e => conflictOfferingIds.Contains(e.OfferingId)).ToList();
                foreach (var pair in conflictPairs)
                {
                    var sourceSlots = conflictEntries.Where(e => e.OfferingId == pair.SourceOfferingId).Select(e => e.TimeSlotId).ToHashSet();
                    foreach (var te in conflictEntries.Where(e => e.OfferingId == pair.TargetOfferingId && sourceSlots.Contains(e.TimeSlotId)))
                        AddViolation("MUTUAL_EXCLUSION", te.OfferingId, "Karşılıklı dışlanan dersler aynı saate çizelgelenmiş.");
                }
            }

            // ── HARD: CROSS_YEAR_CLASH ──
            foreach (var group in entries
                .GroupBy(e => new { e.Offering.StudentGroup.DepartmentId, e.Offering.StudentGroup.Year, e.TimeSlotId })
                .Where(g => g.Select(e => e.OfferingId).Distinct().Count() > 1))
            {
                foreach (var entry in group)
                    AddViolation("CROSS_YEAR_CLASH", entry.OfferingId, $"Aynı bölümün {entry.Offering.StudentGroup.Year}. sınıfına ait birden fazla ders çakışıyor.");
            }

            // ── SOFT: INSTRUCTOR_PREF ──
            foreach (var entry in entries)
            {
                if (preferredByInstructor.TryGetValue(entry.Offering.InstructorId, out var prefSlots) && prefSlots.Count > 0 && !prefSlots.Contains(entry.TimeSlotId))
                    AddViolation("INSTRUCTOR_PREF", entry.OfferingId, $"{entry.Offering.Instructor.LastName} öğretim elemanı, tercih ettiği zaman diliminin dışına atanmış.");
            }

            // ── SOFT: EARLY_LATE_AVOID ──
            if (settings.LunchBreakStart.HasValue && settings.LunchBreakEnd.HasValue)
            {
                foreach (var entry in entries.Where(e => e.TimeSlot.StartTime < settings.LunchBreakEnd.Value && settings.LunchBreakStart.Value < e.TimeSlot.EndTime))
                    AddViolation("EARLY_LATE_AVOID", entry.OfferingId, "Oturum, tanımlı öğle arasına denk geliyor.");
            }

            var allSlotOrders = entries.Select(e => e.TimeSlot.SlotOrder).ToList();
            if (allSlotOrders.Count > 0)
            {
                var minOrder = allSlotOrders.Min();
                var maxOrder = allSlotOrders.Max();
                foreach (var entry in entries.Where(e => e.TimeSlot.SlotOrder == minOrder || e.TimeSlot.SlotOrder == maxOrder))
                    AddViolation("EARLY_LATE_AVOID", entry.OfferingId, "Oturum, çalışma gününün en başına veya en sonuna çizelgelenmiş.");
            }

            // ── SOFT: SESSION_SPREAD ──
            foreach (var offeringGroup in entries.GroupBy(e => e.OfferingId))
            {
                if (offeringGroup.Select(e => e.SessionNumber).Distinct().Count() > 1)
                {
                    if (offeringGroup.GroupBy(e => e.TimeSlot.DayOfWeek).Any(dayGroup => dayGroup.Select(e => e.SessionNumber).Distinct().Count() > 1))
                        AddViolation("SESSION_SPREAD", offeringGroup.Key, "Aynı dersin birden fazla oturumu tek güne yığılmış.");
                }
            }

            // ── SOFT: MAX_CONSECUTIVE ──
            const int MaxConsecutiveThreshold = 3;
            foreach (var instructorDay in entries.GroupBy(e => new { e.Offering.InstructorId, e.TimeSlot.DayOfWeek }))
            {
                var ordered = instructorDay.OrderBy(e => e.TimeSlot.SlotOrder).ToList();
                var consecutive = 1;
                for (var i = 1; i < ordered.Count; i++)
                {
                    if (ordered[i].TimeSlot.StartTime == ordered[i - 1].TimeSlot.EndTime)
                    {
                        consecutive++;
                        if (consecutive > MaxConsecutiveThreshold)
                        {
                            AddViolation("MAX_CONSECUTIVE", ordered[i].OfferingId, $"Öğretim elemanının bir günde {MaxConsecutiveThreshold} saatten fazla ardışık dersi var.");
                            break;
                        }
                    }
                    else
                    {
                        consecutive = 1;
                    }
                }
            }

            // ── SOFT: BUILDING_CHANGE ──
            foreach (var instructorDay in entries.GroupBy(e => new { e.Offering.InstructorId, e.TimeSlot.DayOfWeek }))
            {
                var ordered = instructorDay.OrderBy(e => e.TimeSlot.StartTime).ToList();
                for (var i = 1; i < ordered.Count; i++)
                {
                    if (ordered[i].TimeSlot.StartTime == ordered[i - 1].TimeSlot.EndTime && ordered[i].Room.Building != ordered[i - 1].Room.Building)
                        AddViolation("BUILDING_CHANGE", ordered[i].OfferingId, "Öğretim elemanı ardışık oturumlar arasında bina değiştirmek zorunda.");
                }
            }

            // ── SOFT: ROOM_UTILIZATION ──
            foreach (var entry in entries.Where(e => e.Offering.StudentGroup.StudentCount > 0 && e.Room.Capacity > e.Offering.StudentGroup.StudentCount * 2))
                AddViolation("ROOM_UTILIZATION", entry.OfferingId, $"Derslik verimsiz kullanılıyor: {entry.Room.Capacity} kapasiteli derslikte {entry.Offering.StudentGroup.StudentCount} öğrenci.");

            // ── SOFT: INSTRUCTOR_FAIR ──
            var sessionCountByInstructor = entries
                .GroupBy(e => e.Offering.InstructorId)
                .ToDictionary(g => g.Key, g => g.Select(e => $"{e.OfferingId}:{e.SessionNumber}").Distinct().Count());
            if (sessionCountByInstructor.Count > 1)
            {
                var avg = sessionCountByInstructor.Values.Average();
                foreach (var (instructorId, count) in sessionCountByInstructor.Where(kvp => kvp.Value > avg + 2))
                    AddViolation("INSTRUCTOR_FAIR", null, $"Öğretim elemanı yük dengesizliği: {count} oturum, ortalama {avg:F1}.");
            }

            // ── SOFT: GROUP_GAP ──
            foreach (var groupDay in entries.GroupBy(e => new { e.Offering.StudentGroupId, e.TimeSlot.DayOfWeek }))
            {
                var ordered = groupDay.OrderBy(e => e.TimeSlot.StartTime).ToList();
                for (var i = 1; i < ordered.Count; i++)
                {
                    if (ordered[i].TimeSlot.StartTime > ordered[i - 1].TimeSlot.EndTime)
                        AddViolation("GROUP_GAP", ordered[i].OfferingId, "Öğrenci grubunun aynı gün içinde oturumlar arasında boş saati var.");
                }
            }

            if (violations.Count != 0)
            {
                _context.Violations.AddRange(violations);
                await _context.SaveChangesAsync(cancellationToken);
            }
        }

        private sealed class AvailabilitySnapshot
        {
            public Dictionary<int, HashSet<int>> Unavailable { get; init; } = new();
            public Dictionary<int, HashSet<int>> Preferred { get; init; } = new();
        }

        private sealed class PlacementOption
        {
            public Offering Offering { get; init; } = null!;
            public Room Room { get; init; } = null!;
            public List<TimeSlot> TimeSlots { get; init; } = new();
            public int Penalty { get; init; }
        }

        private sealed class SessionInstance
        {
            public SessionInstance(Offering offering, int sessionNumber)
            {
                Offering = offering;
                SessionNumber = sessionNumber;
            }

            public Offering Offering { get; }
            public int SessionNumber { get; }
            public string Key => $"{Offering.Id}:{SessionNumber}";
        }

        private sealed class SessionAssignment
        {
            public SessionAssignment(Offering offering, int sessionNumber, Room room, List<TimeSlot> timeSlots, int penalty)
            {
                Offering = offering;
                SessionNumber = sessionNumber;
                Room = room;
                TimeSlots = timeSlots;
                Penalty = penalty;
            }

            public Offering Offering { get; }
            public int SessionNumber { get; }
            public Room Room { get; }
            public List<TimeSlot> TimeSlots { get; }
            public int Penalty { get; }
        }

        private sealed class SolverResult
        {
            private SolverResult(bool isFeasible, IReadOnlyCollection<SessionAssignment> assignments, IReadOnlyCollection<string> messages)
            {
                IsFeasible = isFeasible;
                Assignments = assignments;
                Messages = messages;
            }

            public bool IsFeasible { get; }
            public IReadOnlyCollection<SessionAssignment> Assignments { get; }
            public IReadOnlyCollection<string> Messages { get; }
            public int TotalPenalty => Assignments.Sum(x => x.Penalty);

            public static SolverResult Feasible(IReadOnlyCollection<SessionAssignment> assignments) => new(true, assignments, Array.Empty<string>());
            public static SolverResult Infeasible(params string[] messages) => new(false, Array.Empty<SessionAssignment>(), messages);
        }

        private sealed record ConflictPair(int SourceOfferingId, int TargetOfferingId);
    }
}
