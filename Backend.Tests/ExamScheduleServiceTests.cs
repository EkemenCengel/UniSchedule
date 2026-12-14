using Entities;
using Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Services;
using Services.Models;

namespace Backend.Tests
{
    public class ExamScheduleServiceTests
    {
        // ─── Preflight ──────────────────────────────────────────────────────────

        [Fact]
        public async Task PreflightAsync_ReturnsNoExamsIssue_WhenNoExamsDefined()
        {
            await using var context = TestContextFactory.CreateContext(nameof(PreflightAsync_ReturnsNoExamsIssue_WhenNoExamsDefined));
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);
            var service = new ExamScheduleService(context, new ActivityLogService(context));

            var result = await service.PreflightAsync(semesterId);

            Assert.False(result.CanSolve);
            Assert.Contains(result.Issues, i => i.Code == "no-exams");
        }

        [Fact]
        public async Task PreflightAsync_FlagsMissingRoomsAndTimeSlots_WhenInfraEmpty()
        {
            // Exam tanımlı ama oda/timeslot yok: hem no-rooms hem no-time-slots gelmeli.
            await using var context = TestContextFactory.CreateContext(nameof(PreflightAsync_FlagsMissingRoomsAndTimeSlots_WhenInfraEmpty));
            var (_, _, _) = await SeedExamWithoutInfraAsync(context);
            var service = new ExamScheduleService(context, new ActivityLogService(context));

            var result = await service.PreflightAsync(null);

            Assert.False(result.CanSolve);
            Assert.Contains(result.Issues, i => i.Code == "no-rooms");
            Assert.Contains(result.Issues, i => i.Code == "no-time-slots");
        }

        // ─── AutoAssignProctorsAsync ────────────────────────────────────────────

        [Fact]
        public async Task AutoAssignProctorsAsync_ReturnsEmpty_WhenScenarioHasNoSessions()
        {
            await using var context = TestContextFactory.CreateContext(nameof(AutoAssignProctorsAsync_ReturnsEmpty_WhenScenarioHasNoSessions));
            await TestContextFactory.SeedActiveSemesterAsync(context);
            var scenario = new ScheduleScenario { TermId = 1, Name = "empty", Status = ScheduleStatus.Draft };
            context.ScheduleScenarios.Add(scenario);
            await context.SaveChangesAsync();

            var service = new ExamScheduleService(context, new ActivityLogService(context));
            var result = await service.AutoAssignProctorsAsync(scenario.Id, null, null);

            Assert.Equal(0, result.AssignedProctors);
            Assert.Equal(scenario.Id, result.ScenarioId);
        }

        [Fact]
        public async Task AutoAssignProctorsAsync_PreservesManualProctorsAndPreventsCrossSlotDuplicate()
        {
            // Bug #1 tamamlayıcısı regression: manuel proctor varsa auto-assigner aynı slot'ta
            // başka odada o eğitmeni tekrar atamamalı, manuel kayıt korunmalı.
            await using var context = TestContextFactory.CreateContext(nameof(AutoAssignProctorsAsync_PreservesManualProctorsAndPreventsCrossSlotDuplicate));
            var ctx = await SeedTwoExamsSameSlotAsync(context);

            // Auto run #1: clean slate
            var service = new ExamScheduleService(context, new ActivityLogService(context));
            await service.AutoAssignProctorsAsync(ctx.scenarioId, null, null);

            // Convert one auto proctor (instructor B at room 1A) to manual by deleting auto then re-adding manual
            var allProctors = await context.ExamProctors.ToListAsync();
            // Delete ALL auto proctors and replace with one manual: B as Gozetmen at exam-1 room A1 (slot S1)
            context.ExamProctors.RemoveRange(allProctors);
            await context.SaveChangesAsync();
            context.ExamProctors.Add(new ExamProctor
            {
                ExamRoomId = ctx.exam1RoomA1Id,
                InstructorId = ctx.instructorBId,
                Role = ProctorRole.Gozetmen,
                IsAutoAssigned = false
            });
            await context.SaveChangesAsync();

            // Auto run #2: must NOT create another B at slot S1 in any room.
            await service.AutoAssignProctorsAsync(ctx.scenarioId, null, null);

            var final = await context.ExamProctors
                .Include(p => p.ExamRoom).ThenInclude(r => r.ExamSession)
                .ToListAsync();
            // Group instructor B at slot S1
            var bAtSlotS1 = final.Where(p => p.InstructorId == ctx.instructorBId
                                          && p.ExamRoom.ExamSession.TimeSlotId == ctx.slot1Id).ToList();

            Assert.Single(bAtSlotS1); // exactly one (manual)
            Assert.False(bAtSlotS1[0].IsAutoAssigned); // and it's the manual one

            // Same-room duplicate guard
            var sameRoom = final.GroupBy(p => new { p.ExamRoomId, p.InstructorId })
                                .Any(g => g.Count() > 1);
            Assert.False(sameRoom);
        }

        [Fact]
        public async Task AutoAssignProctorsAsync_ReservesCourseInstructorAsChief_BeforeRegularProctors()
        {
            // Regression: aynı tarih+slot'ta iki sınav, salonlar ek gözetmen gerektiriyor (>30 öğrenci).
            // Eski tek-geçiş algoritma B hocasını önce A'nın salonuna Gozetmen yazıyor, sonra
            // B'nin kendi sınavı başgözetmensiz kalıyordu.
            await using var context = TestContextFactory.CreateContext(nameof(AutoAssignProctorsAsync_ReservesCourseInstructorAsChief_BeforeRegularProctors));
            var ctx = await SeedTwoExamsSameSlotAsync(context);
            foreach (var r in await context.ExamRooms.ToListAsync()) r.AllocatedStudents = 40;
            var deptId = (await context.Instructors.FirstAsync()).DepartmentId;
            context.Instructors.Add(new Instructor { Title = "Dr.", FirstName = "C", LastName = "Hoca", Email = "c@b.com", DepartmentId = deptId, IsActive = true, CanProctor = true });
            await context.SaveChangesAsync();

            var service = new ExamScheduleService(context, new ActivityLogService(context));
            var result = await service.AutoAssignProctorsAsync(ctx.scenarioId, null, null);

            var chiefs = await context.ExamProctors.Where(p => p.Role == ProctorRole.Basgozetmen).ToListAsync();
            Assert.Contains(chiefs, p => p.ExamRoomId == ctx.exam1RoomA1Id && p.InstructorId == ctx.instructorAId);
            Assert.Contains(chiefs, p => p.ExamRoomId == ctx.exam2RoomB1Id && p.InstructorId == ctx.instructorBId);
            Assert.Equal(2, result.ChiefProctors);

            // Hiçbir hoca aynı slot'ta iki salonda olmamalı.
            var perInstructor = await context.ExamProctors.GroupBy(p => p.InstructorId).Select(g => g.Count()).ToListAsync();
            Assert.All(perInstructor, c => Assert.Equal(1, c));
        }

        // ─── SolveAsync: ders başına tek sınav + otomatik oluşturma ──────────────

        [Fact]
        public async Task SolveAsync_MergesSectionsOfSameCourse_IntoSingleExam()
        {
            await using var context = TestContextFactory.CreateContext(nameof(SolveAsync_MergesSectionsOfSameCourse_IntoSingleExam));
            var (semesterId, deptId) = await SeedExamInfraAsync(context);

            var instr = new Instructor { Title = "Dr.", FirstName = "A", LastName = "B", Email = "a@b.com", DepartmentId = deptId, IsActive = true };
            context.Instructors.Add(instr);
            var course = new Course { Code = "C1", Name = "Course 1", DepartmentId = deptId };
            context.Courses.Add(course);
            var gA = new StudentGroup { Code = "GA", DepartmentId = deptId, Year = 1, StudentCount = 30 };
            var gB = new StudentGroup { Code = "GB", DepartmentId = deptId, Year = 1, StudentCount = 30 };
            context.StudentGroups.AddRange(gA, gB);
            await context.SaveChangesAsync();

            // Aynı dersin İKİ şubesi (offering), her birinin Final sınavı tanımlı.
            var offA = new Offering { CourseId = course.Id, InstructorId = instr.Id, StudentGroupId = gA.Id, SemesterId = semesterId, ExpectedEnrollment = 30 };
            var offB = new Offering { CourseId = course.Id, InstructorId = instr.Id, StudentGroupId = gB.Id, SemesterId = semesterId, ExpectedEnrollment = 30 };
            context.Offerings.AddRange(offA, offB);
            await context.SaveChangesAsync();
            context.Exams.AddRange(
                new Exam { OfferingId = offA.Id, ExamType = ExamType.Final, DurationMinutes = 60, RequiredSlots = 1 },
                new Exam { OfferingId = offB.Id, ExamType = ExamType.Final, DurationMinutes = 60, RequiredSlots = 1 });
            await context.SaveChangesAsync();

            var service = new ExamScheduleService(context, new ActivityLogService(context));
            var result = await service.SolveAsync(
                new ExamSolveRequestModel
                {
                    SemesterId = semesterId,
                    StartDate = new DateOnly(2026, 6, 1),
                    EndDate = new DateOnly(2026, 6, 5),
                    MinGapDays = 1,
                    SolveTimeoutSeconds = 10,
                    OfferingIds = new List<int> { offA.Id, offB.Id }
                },
                actorUserId: null, actorDepartmentId: null);

            // İki şube tek sınava (ders+tür) birleşti → tek oturum, öğrenci sayısı toplandı.
            Assert.Equal(1, result.TotalExams);
            Assert.Equal(1, result.AssignedExams);
            var sessionCount = await context.ExamSessions.CountAsync(s => s.ScenarioId == result.ScenarioId);
            Assert.Equal(1, sessionCount);
        }

        [Fact]
        public async Task SolveAsync_AutoCreatesExam_ForSelectedOfferingWithoutExam()
        {
            await using var context = TestContextFactory.CreateContext(nameof(SolveAsync_AutoCreatesExam_ForSelectedOfferingWithoutExam));
            var (semesterId, deptId) = await SeedExamInfraAsync(context);

            var instr = new Instructor { Title = "Dr.", FirstName = "A", LastName = "B", Email = "a@b.com", DepartmentId = deptId, IsActive = true };
            context.Instructors.Add(instr);
            var course = new Course { Code = "C9", Name = "No Exam Course", DepartmentId = deptId };
            context.Courses.Add(course);
            var grp = new StudentGroup { Code = "G", DepartmentId = deptId, Year = 1, StudentCount = 25 };
            context.StudentGroups.Add(grp);
            await context.SaveChangesAsync();

            // Sınavı TANIMLI OLMAYAN seçili offering → otomatik oluşturulup dahil edilmeli.
            var offering = new Offering { CourseId = course.Id, InstructorId = instr.Id, StudentGroupId = grp.Id, SemesterId = semesterId, ExpectedEnrollment = 25 };
            context.Offerings.Add(offering);
            await context.SaveChangesAsync();
            Assert.Equal(0, await context.Exams.CountAsync()); // başta hiç sınav yok

            var service = new ExamScheduleService(context, new ActivityLogService(context));
            var result = await service.SolveAsync(
                new ExamSolveRequestModel
                {
                    SemesterId = semesterId,
                    StartDate = new DateOnly(2026, 6, 1),
                    EndDate = new DateOnly(2026, 6, 5),
                    MinGapDays = 1,
                    SolveTimeoutSeconds = 10,
                    OfferingIds = new List<int> { offering.Id }
                },
                actorUserId: null, actorDepartmentId: null);

            // Varsayılan Final sınavı otomatik oluştu ve programa dahil oldu.
            Assert.Equal(1, result.AssignedExams);
            var exams = await context.Exams.ToListAsync();
            Assert.Single(exams);
            Assert.Equal(ExamType.Final, exams[0].ExamType);
            Assert.Equal(offering.Id, exams[0].OfferingId);
            var sessionCount = await context.ExamSessions.CountAsync(s => s.ScenarioId == result.ScenarioId);
            Assert.Equal(1, sessionCount);
        }

        [Fact]
        public async Task SolveAsync_MergedExam_VisibleToAllSectionGroupsAndInstructors()
        {
            // Regresyon: birleştirilmiş sınav tek temsilci offering'e bağlanır; ama grup/eğitmen
            // görünümü DERS ÜYELİĞİ ile eşlendiğinden temsilci OLMAYAN şubenin grubu/eğitmeni de görmeli.
            await using var context = TestContextFactory.CreateContext(nameof(SolveAsync_MergedExam_VisibleToAllSectionGroupsAndInstructors));
            var (semesterId, deptId) = await SeedExamInfraAsync(context);

            var instrA = new Instructor { Title = "Dr.", FirstName = "A", LastName = "A", Email = "a@b.com", DepartmentId = deptId, IsActive = true };
            var instrB = new Instructor { Title = "Dr.", FirstName = "B", LastName = "B", Email = "b@b.com", DepartmentId = deptId, IsActive = true };
            context.Instructors.AddRange(instrA, instrB);
            var course = new Course { Code = "C1", Name = "Course 1", DepartmentId = deptId };
            context.Courses.Add(course);
            var gA = new StudentGroup { Code = "GA", DepartmentId = deptId, Year = 1, StudentCount = 20 };
            var gB = new StudentGroup { Code = "GB", DepartmentId = deptId, Year = 1, StudentCount = 20 };
            context.StudentGroups.AddRange(gA, gB);
            await context.SaveChangesAsync();

            var offA = new Offering { CourseId = course.Id, InstructorId = instrA.Id, StudentGroupId = gA.Id, SemesterId = semesterId, ExpectedEnrollment = 20 };
            var offB = new Offering { CourseId = course.Id, InstructorId = instrB.Id, StudentGroupId = gB.Id, SemesterId = semesterId, ExpectedEnrollment = 20 };
            context.Offerings.AddRange(offA, offB);
            await context.SaveChangesAsync();
            // offA'nın sınavı önce eklenir → temsilci offA (grup gA, eğitmen A). gB/B temsilci DEĞİL.
            context.Exams.AddRange(
                new Exam { OfferingId = offA.Id, ExamType = ExamType.Final, DurationMinutes = 60, RequiredSlots = 1 },
                new Exam { OfferingId = offB.Id, ExamType = ExamType.Final, DurationMinutes = 60, RequiredSlots = 1 });
            await context.SaveChangesAsync();

            var service = new ExamScheduleService(context, new ActivityLogService(context));
            var result = await service.SolveAsync(
                new ExamSolveRequestModel
                {
                    SemesterId = semesterId,
                    StartDate = new DateOnly(2026, 6, 1),
                    EndDate = new DateOnly(2026, 6, 5),
                    MinGapDays = 1,
                    SolveTimeoutSeconds = 10,
                    OfferingIds = new List<int> { offA.Id, offB.Id }
                },
                actorUserId: null, actorDepartmentId: null);

            // Temsilci grup (gA) ve temsilci OLMAYAN grup (gB) — ikisi de sınavı görmeli.
            Assert.Single((await service.GetByGroupAsync(gA.Id, result.ScenarioId)).Items);
            Assert.Single((await service.GetByGroupAsync(gB.Id, result.ScenarioId)).Items);
            // Temsilci eğitmen (A) ve temsilci OLMAYAN eğitmen (B) — ikisi de görmeli.
            Assert.Single((await service.GetByInstructorAsync(instrA.Id, result.ScenarioId)).Items);
            Assert.Single((await service.GetByInstructorAsync(instrB.Id, result.ScenarioId)).Items);
        }

        // ─── Helpers ────────────────────────────────────────────────────────────

        // Sınav çözümü için ortak altyapı: aktif dönem, bölüm, sınav kapasiteli odalar ve
        // hafta içi (Pzt-Cum) zaman dilimleri. Test başına ders/şube/sınav eklenir.
        private static async Task<(int semesterId, int deptId)> SeedExamInfraAsync(Repositories.Data.AppDbContext context)
        {
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);
            var dept = new Department { Code = "T", Name = "Test" };
            context.Departments.Add(dept);
            foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                context.TimeSlots.Add(new TimeSlot { DayOfWeek = day, SlotOrder = 1, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(11, 0, 0), IsLunch = false });
            }
            context.Rooms.AddRange(
                new Room { RoomNumber = "101", Building = "A", Capacity = 60, CapacityExam = 50, FacultyId = 1 },
                new Room { RoomNumber = "102", Building = "A", Capacity = 60, CapacityExam = 50, FacultyId = 1 });
            await context.SaveChangesAsync();
            return (semesterId, dept.Id);
        }

        private static async Task<(int semesterId, int courseId, int offeringId)>
            SeedExamWithoutInfraAsync(Repositories.Data.AppDbContext context)
        {
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);
            var dept = new Department { Code = "T", Name = "Test" };
            context.Departments.Add(dept);
            await context.SaveChangesAsync();

            var instr = new Instructor { Title = "Dr.", FirstName = "A", LastName = "B", Email = "a@b.com", DepartmentId = dept.Id, IsActive = true };
            context.Instructors.Add(instr);
            var course = new Course { Code = "T1", Name = "T1", DepartmentId = dept.Id };
            context.Courses.Add(course);
            var grp = new StudentGroup { Code = "G", DepartmentId = dept.Id, Year = 1, StudentCount = 30 };
            context.StudentGroups.Add(grp);
            await context.SaveChangesAsync();

            var offering = new Offering { CourseId = course.Id, InstructorId = instr.Id, StudentGroupId = grp.Id, SemesterId = semesterId, ExpectedEnrollment = 30 };
            context.Offerings.Add(offering);
            await context.SaveChangesAsync();

            var exam = new Exam { OfferingId = offering.Id, ExamType = ExamType.Final, DurationMinutes = 90, RequiredSlots = 1 };
            context.Exams.Add(exam);
            await context.SaveChangesAsync();

            return (semesterId, course.Id, offering.Id);
        }

        private record SameSlotFixture(
            int scenarioId,
            int exam1RoomA1Id,
            int exam2RoomB1Id,
            int instructorAId,
            int instructorBId,
            int slot1Id);

        private static async Task<SameSlotFixture> SeedTwoExamsSameSlotAsync(Repositories.Data.AppDbContext context)
        {
            // Two exams at the same (date, slot) but different rooms.
            // Two instructors A and B, both CanProctor.
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);
            var slot1 = new TimeSlot { DayOfWeek = DayOfWeek.Monday, SlotOrder = 1, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(10, 0, 0), IsLunch = false };
            context.TimeSlots.Add(slot1);

            var dept = new Department { Code = "T", Name = "Test" };
            context.Departments.Add(dept);
            await context.SaveChangesAsync();

            var instrA = new Instructor { Title = "Dr.", FirstName = "A", LastName = "Hoca", Email = "a@b.com", DepartmentId = dept.Id, IsActive = true, CanProctor = true };
            var instrB = new Instructor { Title = "Dr.", FirstName = "B", LastName = "Hoca", Email = "b@b.com", DepartmentId = dept.Id, IsActive = true, CanProctor = true };
            context.Instructors.AddRange(instrA, instrB);
            await context.SaveChangesAsync();

            var courseA = new Course { Code = "C1", Name = "Course1", DepartmentId = dept.Id };
            var courseB = new Course { Code = "C2", Name = "Course2", DepartmentId = dept.Id };
            context.Courses.AddRange(courseA, courseB);
            var grpA = new StudentGroup { Code = "GA", DepartmentId = dept.Id, Year = 1, StudentCount = 30 };
            var grpB = new StudentGroup { Code = "GB", DepartmentId = dept.Id, Year = 1, StudentCount = 30 };
            context.StudentGroups.AddRange(grpA, grpB);
            await context.SaveChangesAsync();

            var offA = new Offering { CourseId = courseA.Id, InstructorId = instrA.Id, StudentGroupId = grpA.Id, SemesterId = semesterId, ExpectedEnrollment = 30 };
            var offB = new Offering { CourseId = courseB.Id, InstructorId = instrB.Id, StudentGroupId = grpB.Id, SemesterId = semesterId, ExpectedEnrollment = 30 };
            context.Offerings.AddRange(offA, offB);
            await context.SaveChangesAsync();

            var examA = new Exam { OfferingId = offA.Id, ExamType = ExamType.Final, DurationMinutes = 90, RequiredSlots = 1 };
            var examB = new Exam { OfferingId = offB.Id, ExamType = ExamType.Final, DurationMinutes = 90, RequiredSlots = 1 };
            context.Exams.AddRange(examA, examB);

            var room1 = new Room { RoomNumber = "101", Building = "A", Capacity = 50, CapacityExam = 40, FacultyId = 1 };
            var room2 = new Room { RoomNumber = "102", Building = "A", Capacity = 50, CapacityExam = 40, FacultyId = 1 };
            context.Rooms.AddRange(room1, room2);

            var scenario = new ScheduleScenario { TermId = semesterId, Name = "test", Status = ScheduleStatus.Draft };
            context.ScheduleScenarios.Add(scenario);
            await context.SaveChangesAsync();

            // Two exam sessions, SAME slot, SAME date — different rooms
            var sessionA = new ExamSession { ExamId = examA.Id, ScenarioId = scenario.Id, ExamDate = new DateOnly(2026, 6, 1), TimeSlotId = slot1.Id };
            var sessionB = new ExamSession { ExamId = examB.Id, ScenarioId = scenario.Id, ExamDate = new DateOnly(2026, 6, 1), TimeSlotId = slot1.Id };
            context.ExamSessions.AddRange(sessionA, sessionB);
            await context.SaveChangesAsync();

            var examRoomA1 = new ExamRoom { ExamSessionId = sessionA.Id, RoomId = room1.Id, AllocatedStudents = 30 };
            var examRoomB1 = new ExamRoom { ExamSessionId = sessionB.Id, RoomId = room2.Id, AllocatedStudents = 30 };
            context.ExamRooms.AddRange(examRoomA1, examRoomB1);
            await context.SaveChangesAsync();

            return new SameSlotFixture(scenario.Id, examRoomA1.Id, examRoomB1.Id, instrA.Id, instrB.Id, slot1.Id);
        }
    }
}
