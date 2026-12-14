using Entities;
using Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Repositories;
using Services;

namespace Backend.Tests
{
    /// <summary>
    /// Regression tests for ExamService validation logic added in the proctor &
    /// exam-room conflict fix sweep.
    /// </summary>
    public class ExamServiceTests
    {
        private static ExamService BuildService(Repositories.Data.AppDbContext context)
        {
            return new ExamService(
                new GenericRepository<Exam>(context),
                new GenericRepository<ExamSession>(context),
                new GenericRepository<ExamRoom>(context),
                new GenericRepository<ExamProctor>(context));
        }

        private static async Task<(int sessionAId, int sessionBId, int roomA1Id, int roomA2Id, int roomBId, int instructorId)>
            SeedFixtureAsync(Repositories.Data.AppDbContext context)
        {
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);

            // Two time slots so we can test cross-slot conflict resolution
            var slot1 = new TimeSlot { DayOfWeek = DayOfWeek.Monday, SlotOrder = 1, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(10, 0, 0), IsLunch = false };
            var slot2 = new TimeSlot { DayOfWeek = DayOfWeek.Monday, SlotOrder = 2, StartTime = new TimeSpan(10, 0, 0), EndTime = new TimeSpan(11, 0, 0), IsLunch = false };
            context.TimeSlots.AddRange(slot1, slot2);

            var dept = new Department { Code = "T", Name = "Test" };
            context.Departments.Add(dept);
            await context.SaveChangesAsync();

            var instr = new Instructor { Title = "Dr.", FirstName = "Test", LastName = "Hoca", Email = "th@example.com", DepartmentId = dept.Id, IsActive = true, CanProctor = true };
            context.Instructors.Add(instr);

            var course = new Course { Code = "T101", Name = "Test", DepartmentId = dept.Id };
            context.Courses.Add(course);
            await context.SaveChangesAsync();

            var group = new StudentGroup { Code = "T1A", DepartmentId = dept.Id, Year = 1, StudentCount = 30 };
            context.StudentGroups.Add(group);
            await context.SaveChangesAsync();

            var offering = new Offering { CourseId = course.Id, InstructorId = instr.Id, StudentGroupId = group.Id, SemesterId = semesterId };
            context.Offerings.Add(offering);
            await context.SaveChangesAsync();

            var exam = new Exam { OfferingId = offering.Id, ExamType = ExamType.Final, DurationMinutes = 90, RequiredSlots = 1 };
            context.Exams.Add(exam);
            await context.SaveChangesAsync();

            var sessionA = new ExamSession { ExamId = exam.Id, ScenarioId = 1, ExamDate = new DateOnly(2026, 6, 1), TimeSlotId = slot1.Id };
            var sessionB = new ExamSession { ExamId = exam.Id, ScenarioId = 1, ExamDate = new DateOnly(2026, 6, 1), TimeSlotId = slot2.Id };
            context.ExamSessions.AddRange(sessionA, sessionB);
            await context.SaveChangesAsync();

            var room1 = new Room { RoomNumber = "101", Building = "A", Capacity = 50, CapacityExam = 40, FacultyId = 1 };
            var room2 = new Room { RoomNumber = "102", Building = "A", Capacity = 30, CapacityExam = 20, FacultyId = 1 };
            context.Rooms.AddRange(room1, room2);
            await context.SaveChangesAsync();

            var examRoomA1 = new ExamRoom { ExamSessionId = sessionA.Id, RoomId = room1.Id, AllocatedStudents = 30 };
            var examRoomA2 = new ExamRoom { ExamSessionId = sessionA.Id, RoomId = room2.Id, AllocatedStudents = 10 };
            var examRoomB  = new ExamRoom { ExamSessionId = sessionB.Id, RoomId = room1.Id, AllocatedStudents = 30 };
            context.ExamRooms.AddRange(examRoomA1, examRoomA2, examRoomB);
            await context.SaveChangesAsync();

            return (sessionA.Id, sessionB.Id, examRoomA1.Id, examRoomA2.Id, examRoomB.Id, instr.Id);
        }

        // ─── AssignProctorAsync ──────────────────────────────────────────────────

        [Fact]
        public async Task AssignProctorAsync_AllowsValidAssignment()
        {
            await using var context = TestContextFactory.CreateContext(nameof(AssignProctorAsync_AllowsValidAssignment));
            var (_, _, roomA1, _, _, instrId) = await SeedFixtureAsync(context);
            var service = BuildService(context);

            var result = await service.AssignProctorAsync(new ExamProctor { ExamRoomId = roomA1, InstructorId = instrId, Role = ProctorRole.Gozetmen });

            Assert.NotEqual(0, result.Id);
        }

        [Fact]
        public async Task AssignProctorAsync_RejectsSameRoomDuplicate()
        {
            // Bug #1: Aynı (oda, eğitmen) çifti için ikinci satır eklenmemeli.
            await using var context = TestContextFactory.CreateContext(nameof(AssignProctorAsync_RejectsSameRoomDuplicate));
            var (_, _, roomA1, _, _, instrId) = await SeedFixtureAsync(context);
            var service = BuildService(context);

            await service.AssignProctorAsync(new ExamProctor { ExamRoomId = roomA1, InstructorId = instrId, Role = ProctorRole.Basgozetmen });

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.AssignProctorAsync(new ExamProctor { ExamRoomId = roomA1, InstructorId = instrId, Role = ProctorRole.Gozetmen }));

            Assert.Contains("zaten gözetmen", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task AssignProctorAsync_RejectsCrossRoomSameSlotConflict()
        {
            // Bug #2: Aynı eğitmen aynı (tarih, slot) için başka odada zaten gözetmense reddet.
            // sessionA'nın iki odası (roomA1, roomA2) AYNI slot/tarihtedir — kişi ikisinde birden olamaz.
            await using var context = TestContextFactory.CreateContext(nameof(AssignProctorAsync_RejectsCrossRoomSameSlotConflict));
            var (_, _, roomA1, roomA2, _, instrId) = await SeedFixtureAsync(context);
            var service = BuildService(context);

            await service.AssignProctorAsync(new ExamProctor { ExamRoomId = roomA1, InstructorId = instrId, Role = ProctorRole.Basgozetmen });

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.AssignProctorAsync(new ExamProctor { ExamRoomId = roomA2, InstructorId = instrId, Role = ProctorRole.Gozetmen }));

            Assert.Contains("aynı saatte başka bir salonda zaten gözetmen", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task AssignProctorAsync_AllowsDifferentSlotsForSameInstructor()
        {
            // Sessions A and B are on different time slots — same instructor SHOULD be allowed in both.
            await using var context = TestContextFactory.CreateContext(nameof(AssignProctorAsync_AllowsDifferentSlotsForSameInstructor));
            var (_, _, roomA1, _, roomB, instrId) = await SeedFixtureAsync(context);
            var service = BuildService(context);

            await service.AssignProctorAsync(new ExamProctor { ExamRoomId = roomA1, InstructorId = instrId, Role = ProctorRole.Basgozetmen });
            var second = await service.AssignProctorAsync(new ExamProctor { ExamRoomId = roomB, InstructorId = instrId, Role = ProctorRole.Basgozetmen });

            Assert.NotEqual(0, second.Id);
        }

        [Fact]
        public async Task AssignProctorAsync_ThrowsKeyNotFound_WhenExamRoomDoesNotExist()
        {
            await using var context = TestContextFactory.CreateContext(nameof(AssignProctorAsync_ThrowsKeyNotFound_WhenExamRoomDoesNotExist));
            var (_, _, _, _, _, instrId) = await SeedFixtureAsync(context);
            var service = BuildService(context);

            await Assert.ThrowsAsync<KeyNotFoundException>(() =>
                service.AssignProctorAsync(new ExamProctor { ExamRoomId = 99999, InstructorId = instrId, Role = ProctorRole.Gozetmen }));
        }

        // ─── CreateAsync (offering, examType) uniqueness ─────────────────────────

        [Fact]
        public async Task CreateAsync_RejectsDuplicateOfferingExamType()
        {
            // Önceki #5: Aynı offering+ExamType için ikinci Exam yaratılamamalı.
            await using var context = TestContextFactory.CreateContext(nameof(CreateAsync_RejectsDuplicateOfferingExamType));
            var (_, _, roomA1, _, _, _) = await SeedFixtureAsync(context);
            var service = BuildService(context);

            // Fixture zaten OfferingId=1 için Final yaratıyor. Aynı türden ikincisi → InvalidOperation.
            var offeringId = await context.Offerings.Select(o => o.Id).FirstAsync();
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.CreateAsync(new Exam { OfferingId = offeringId, ExamType = ExamType.Final, DurationMinutes = 90, RequiredSlots = 1 }));

            Assert.Contains("'Final' türünde bir sınav zaten mevcut", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task CreateAsync_AllowsDifferentExamTypeForSameOffering()
        {
            // Aynı offering için farklı ExamType (Vize vs Final) izinli olmalı.
            await using var context = TestContextFactory.CreateContext(nameof(CreateAsync_AllowsDifferentExamTypeForSameOffering));
            await SeedFixtureAsync(context);
            var service = BuildService(context);
            var offeringId = await context.Offerings.Select(o => o.Id).FirstAsync();

            var vize = await service.CreateAsync(new Exam { OfferingId = offeringId, ExamType = ExamType.Vize, DurationMinutes = 60, RequiredSlots = 1 });

            Assert.NotEqual(0, vize.Id);
            Assert.Equal(ExamType.Vize, vize.ExamType);
        }

        // ─── AddRoomAsync ────────────────────────────────────────────────────────

        [Fact]
        public async Task AddRoomAsync_RejectsDuplicateSessionRoomPair()
        {
            // Bug #2 tamamlayıcısı: (ExamSessionId, RoomId) çifti tekrar eklenemez.
            await using var context = TestContextFactory.CreateContext(nameof(AddRoomAsync_RejectsDuplicateSessionRoomPair));
            var (sessionA, _, _, _, _, _) = await SeedFixtureAsync(context);
            var service = BuildService(context);

            // SessionA already has rooms 1 and 2 from the fixture. Try to re-add room 1.
            var room1Id = await context.Rooms.OrderBy(r => r.Id).Select(r => r.Id).FirstAsync();

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.AddRoomAsync(new ExamRoom { ExamSessionId = sessionA, RoomId = room1Id, AllocatedStudents = 5 }));

            Assert.Contains("zaten atanmış", ex.Message, StringComparison.OrdinalIgnoreCase);
        }
    }
}
