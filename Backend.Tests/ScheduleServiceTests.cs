using Entities;
using Microsoft.EntityFrameworkCore;
using Repositories.Data;
using Services;

namespace Backend.Tests
{
    public class ScheduleServiceTests
    {
        [Fact]
        public async Task PreflightAsync_ReturnsNoOfferingsIssue_WhenSemesterHasNoOfferings()
        {
            await using var context = TestContextFactory.CreateContext(nameof(PreflightAsync_ReturnsNoOfferingsIssue_WhenSemesterHasNoOfferings));
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);
            var activityLogService = new ActivityLogService(context);
            var service = new ScheduleService(context, activityLogService);

            var result = await service.PreflightAsync(semesterId);

            Assert.False(result.CanSolve);
            Assert.Contains(result.Issues, issue => issue.Code == "no-offerings");
        }

        [Fact]
        public async Task PreflightAsync_ResolvesActiveSemester_WhenIdNotProvided()
        {
            await using var context = TestContextFactory.CreateContext(nameof(PreflightAsync_ResolvesActiveSemester_WhenIdNotProvided));
            await TestContextFactory.SeedActiveSemesterAsync(context);
            var service = new ScheduleService(context, new ActivityLogService(context));

            // Pass null → should resolve active semester (not throw)
            var result = await service.PreflightAsync(null);

            Assert.NotNull(result);
            Assert.False(result.CanSolve);
        }

        [Fact]
        public async Task GetStatusAsync_ReturnsNull_WhenNoScheduleExistsYet()
        {
            await using var context = TestContextFactory.CreateContext(nameof(GetStatusAsync_ReturnsNull_WhenNoScheduleExistsYet));
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);
            var service = new ScheduleService(context, new ActivityLogService(context));

            var result = await service.GetStatusAsync(semesterId);

            Assert.Null(result);
        }

        [Fact]
        public async Task GetViolationsAsync_ReturnsEmptyList_WhenScheduleHasNoViolations()
        {
            await using var context = TestContextFactory.CreateContext(nameof(GetViolationsAsync_ReturnsEmptyList_WhenScheduleHasNoViolations));
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);
            // Persist an empty schedule
            var schedule = new Schedule { SemesterId = semesterId, Status = Entities.Enums.ScheduleStatus.Draft, IsFeasible = true, HardViolations = 0, SoftScore = 0, SolveDuration = 0 };
            context.Schedules.Add(schedule);
            await context.SaveChangesAsync();

            var service = new ScheduleService(context, new ActivityLogService(context));
            var result = await service.GetViolationsAsync(schedule.Id, null);

            Assert.Empty(result);
        }

        [Fact]
        public async Task SolveAsync_ThrowsInvalidOperation_WhenPreflightFails()
        {
            // Boş semester: no offerings, no rooms → preflight fail → SolveAsync should throw.
            await using var context = TestContextFactory.CreateContext(nameof(SolveAsync_ThrowsInvalidOperation_WhenPreflightFails));
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);
            var service = new ScheduleService(context, new ActivityLogService(context));

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.SolveAsync(
                    new Services.Models.ScheduleSolveRequestModel { SemesterId = semesterId, OverwriteExistingDraft = false, PublishAfterSolve = false },
                    actorUserId: null,
                    actorDepartmentId: null));
        }

        // REGRESYON (çizelge görüntüleme hatası): görüntüleme/durum çözümü, eski bir Published yerine
        // EN SON OLUŞTURULAN (Draft) çizelgeyi döndürmeli. Eski sıralama Published'ı öne aldığından
        // yeni üretilen çizelge "görünmüyordu" ve "en üstte" kalmıyordu.
        [Fact]
        public async Task GetStatusAsync_ReturnsNewestSchedule_NotOlderPublished()
        {
            await using var context = TestContextFactory.CreateContext(nameof(GetStatusAsync_ReturnsNewestSchedule_NotOlderPublished));
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);

            var oldPublished = new Schedule { SemesterId = semesterId, Status = Entities.Enums.ScheduleStatus.Published, IsFeasible = true, PublishedAt = DateTime.UtcNow.AddDays(-1) };
            context.Schedules.Add(oldPublished);
            await context.SaveChangesAsync();

            var newDraft = new Schedule { SemesterId = semesterId, Status = Entities.Enums.ScheduleStatus.Draft, IsFeasible = true };
            context.Schedules.Add(newDraft);
            await context.SaveChangesAsync();

            var service = new ScheduleService(context, new ActivityLogService(context));
            var result = await service.GetStatusAsync(null);

            Assert.NotNull(result);
            Assert.Equal(newDraft.Id, result!.ScheduleId);
            Assert.Equal("draft", result.Status);
        }

        // REGRESYON (dönem ikiliği): Schedule (legacy Semester FK) ile Offering (AcademicTerm FK)
        // ayrı dönem modelleri kullandığından, semesterId verilmediğinde çizelge AKTİF Semester'a
        // bağlı olmasa bile görüntülemede bulunabilmeli (aksi halde solve'lanan çizelge gizleniyordu).
        [Fact]
        public async Task GetStatusAsync_ReturnsSchedule_EvenWhenScheduleSemesterIsNotActive()
        {
            await using var context = TestContextFactory.CreateContext(nameof(GetStatusAsync_ReturnsSchedule_EvenWhenScheduleSemesterIsNotActive));
            await TestContextFactory.SeedActiveSemesterAsync(context); // aktif Semester'da HİÇ çizelge yok

            var otherSemester = new Semester { Year = 2027, Period = Entities.Enums.SemesterPeriod.Spring, Name = "2027 Spring", IsActive = false };
            context.Semesters.Add(otherSemester);
            await context.SaveChangesAsync();

            var schedule = new Schedule { SemesterId = otherSemester.Id, Status = Entities.Enums.ScheduleStatus.Draft, IsFeasible = true };
            context.Schedules.Add(schedule);
            await context.SaveChangesAsync();

            var service = new ScheduleService(context, new ActivityLogService(context));
            var result = await service.GetStatusAsync(null);

            Assert.NotNull(result);
            Assert.Equal(schedule.Id, result!.ScheduleId);
        }

        // REGRESYON: arşivlenmiş çizelgeler görüntülemede "güncel" olarak seçilmemeli.
        [Fact]
        public async Task GetStatusAsync_IgnoresArchivedSchedules()
        {
            await using var context = TestContextFactory.CreateContext(nameof(GetStatusAsync_IgnoresArchivedSchedules));
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);

            var activeDraft = new Schedule { SemesterId = semesterId, Status = Entities.Enums.ScheduleStatus.Draft, IsFeasible = true };
            context.Schedules.Add(activeDraft);
            await context.SaveChangesAsync();

            // Daha SONRA eklenen (daha yeni) ama arşivlenmiş çizelge seçilmemeli.
            var newerArchived = new Schedule { SemesterId = semesterId, Status = Entities.Enums.ScheduleStatus.Archived, IsFeasible = true };
            context.Schedules.Add(newerArchived);
            await context.SaveChangesAsync();

            var service = new ScheduleService(context, new ActivityLogService(context));
            var result = await service.GetStatusAsync(null);

            Assert.NotNull(result);
            Assert.Equal(activeDraft.Id, result!.ScheduleId);
        }

        // REGRESYON (TERM-01): Schedule legacy Semester'a, Offering AcademicTerm'e bağlıdır. Frontend
        // AcademicTerm Id'sini "semesterId" diye gönderir. AYNI Id'li legacy Semester yoksa eskiden
        // "Semester not found" fırlatılıp çizelge HİÇ oluşmuyordu. Artık çökmemeli ve karşılık gelen
        // legacy Semester türetilmelidir.
        [Fact]
        public async Task PreflightAsync_DoesNotThrow_AndProvisionsLegacySemester_WhenTermHasNoMatchingLegacy()
        {
            await using var context = TestContextFactory.CreateContext(nameof(PreflightAsync_DoesNotThrow_AndProvisionsLegacySemester_WhenTermHasNoMatchingLegacy));
            var term = new AcademicTerm
            {
                UniversityId = 1,
                Name = "2027-2028 Guz",
                SemesterType = Entities.Enums.SemesterPeriod.Guz,
                StartDate = new DateOnly(2027, 9, 1),
                EndDate = new DateOnly(2028, 1, 15),
                IsActive = true
            };
            context.AcademicTerms.Add(term);
            await context.SaveChangesAsync();
            // Bilerek HİÇBİR legacy Semester seed edilmiyor (dönem ikiliği ayrışması).

            var service = new ScheduleService(context, new ActivityLogService(context));
            var result = await service.PreflightAsync(term.Id); // eski kodda KeyNotFoundException fırlardı

            Assert.NotNull(result);
            Assert.True(await context.Semesters.AnyAsync(s => s.Name == term.Name)); // legacy türetildi
        }

        // REGRESYON (TERM-01): Offering AcademicTerm Id'si ile sorgulanmalı; ayrışmış dönemde bile
        // açılan dersler bulunmalı (eskiden legacy Semester Id ile sorgulandığından boş dönüyordu).
        [Fact]
        public async Task PreflightAsync_FindsOfferingsAndInfra_OnDivergedTerm()
        {
            await using var context = TestContextFactory.CreateContext(nameof(PreflightAsync_FindsOfferingsAndInfra_OnDivergedTerm));
            var term = new AcademicTerm
            {
                UniversityId = 1,
                Name = "2027 Guz",
                SemesterType = Entities.Enums.SemesterPeriod.Guz,
                StartDate = new DateOnly(2027, 9, 1),
                EndDate = new DateOnly(2028, 1, 15),
                IsActive = true
            };
            context.AcademicTerms.Add(term);
            var dept = new Department { Code = "T", Name = "Test" };
            context.Departments.Add(dept);
            await context.SaveChangesAsync();

            var instr = new Instructor { Title = "Dr.", FirstName = "A", LastName = "B", Email = "a@b.com", DepartmentId = dept.Id, IsActive = true };
            var course = new Course { Code = "T1", Name = "T1", DepartmentId = dept.Id };
            var grp = new StudentGroup { Code = "G", DepartmentId = dept.Id, Year = 1, StudentCount = 30 };
            context.Instructors.Add(instr);
            context.Courses.Add(course);
            context.StudentGroups.Add(grp);
            await context.SaveChangesAsync();

            // Offering AcademicTerm'e bağlı (TermId = term.Id); AYNI Id'li legacy Semester yok.
            context.Offerings.Add(new Offering { CourseId = course.Id, InstructorId = instr.Id, StudentGroupId = grp.Id, TermId = term.Id, ExpectedEnrollment = 30, WeeklySessionCount = 1, SessionDurationSlots = 1 });
            context.Rooms.Add(new Room { Code = "A101", Name = "A101", Capacity = 60, CapacityLecture = 60, RoomType = Entities.Enums.RoomType.Classroom, FacultyId = 1, IsActive = true });
            context.TimeSlots.Add(new TimeSlot { TermId = term.Id, DayOfWeek = DayOfWeek.Monday, SlotOrder = 1, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(10, 0, 0) });
            await context.SaveChangesAsync();

            var service = new ScheduleService(context, new ActivityLogService(context));
            var result = await service.PreflightAsync(term.Id);

            // Offering AcademicTerm Id'siyle bulundu → altyapı eksiklik uyarıları OLMAMALI.
            Assert.DoesNotContain(result.Issues, i => i.Code == "no-offerings");
            Assert.DoesNotContain(result.Issues, i => i.Code == "no-rooms");
            Assert.DoesNotContain(result.Issues, i => i.Code == "no-time-slots");
        }
    }
}
