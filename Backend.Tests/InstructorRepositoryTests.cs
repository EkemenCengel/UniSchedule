using Entities;
using Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Backend.Tests
{
    /// <summary>
    /// Regression tests for the soft-delete + unique-index bug fixed in
    /// InstructorRepository.ReplaceAvailabilityAsync.
    /// </summary>
    public class InstructorRepositoryTests
    {
        private static async Task<(int instrId, int slotId, int semesterId)> SeedAsync(Repositories.Data.AppDbContext context)
        {
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);

            var dept = new Department { Code = "T", Name = "Test" };
            context.Departments.Add(dept);
            await context.SaveChangesAsync();

            var instr = new Instructor { Title = "Dr.", FirstName = "Test", LastName = "Hoca", Email = "th@example.com", DepartmentId = dept.Id, IsActive = true };
            context.Instructors.Add(instr);

            var slot = new TimeSlot { DayOfWeek = DayOfWeek.Monday, SlotOrder = 1, StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(10, 0, 0), IsLunch = false };
            context.TimeSlots.Add(slot);
            await context.SaveChangesAsync();

            return (instr.Id, slot.Id, semesterId);
        }

        [Fact]
        public async Task ReplaceAvailabilityAsync_FirstSave_PersistsRows()
        {
            await using var context = TestContextFactory.CreateContext(nameof(ReplaceAvailabilityAsync_FirstSave_PersistsRows));
            var (instrId, slotId, semId) = await SeedAsync(context);
            var repo = new InstructorRepository(context);

            await repo.ReplaceAvailabilityAsync(instrId, new[]
            {
                new InstructorAvailability { InstructorId = instrId, TimeSlotId = slotId, SemesterId = semId, Status = AvailabilityStatus.Unavailable }
            });

            var rows = await context.Set<InstructorAvailability>().Where(a => a.InstructorId == instrId).ToListAsync();
            Assert.Single(rows);
            Assert.Equal(AvailabilityStatus.Unavailable, rows[0].Status);
        }

        [Fact]
        public async Task ReplaceAvailabilityAsync_SecondSave_DoesNotThrowDuplicateAndReplacesCleanly()
        {
            // Original bug: GenericRepository.DeleteAsync soft-deletes (IsDeleted=true), and the
            // unique index (InstructorId, TimeSlotId, SemesterId) at the DB level still includes
            // those rows, so the next INSERT exploded with "Duplicate entry '2-40-1'".
            // Fix uses IgnoreQueryFilters() + RemoveRange — confirm second save works AND no
            // soft-deleted leftover survives.
            await using var context = TestContextFactory.CreateContext(nameof(ReplaceAvailabilityAsync_SecondSave_DoesNotThrowDuplicateAndReplacesCleanly));
            var (instrId, slotId, semId) = await SeedAsync(context);
            var repo = new InstructorRepository(context);

            await repo.ReplaceAvailabilityAsync(instrId, new[]
            {
                new InstructorAvailability { InstructorId = instrId, TimeSlotId = slotId, SemesterId = semId, Status = AvailabilityStatus.Unavailable }
            });

            // Second save with SAME (instructor, slot, semester) but different status — must not throw.
            await repo.ReplaceAvailabilityAsync(instrId, new[]
            {
                new InstructorAvailability { InstructorId = instrId, TimeSlotId = slotId, SemesterId = semId, Status = AvailabilityStatus.Preferred }
            });

            // Total physical rows (including soft-deleted) for this instructor must be exactly 1.
            var allPhysical = await context.Set<InstructorAvailability>()
                .IgnoreQueryFilters()
                .Where(a => a.InstructorId == instrId)
                .ToListAsync();
            Assert.Single(allPhysical);
            Assert.False(allPhysical[0].IsDeleted);
            Assert.Equal(AvailabilityStatus.Preferred, allPhysical[0].Status);
        }

        // ─── Soft-delete + unique-index sweep: AddOrRestoreAsync ─────────────────

        [Fact]
        public async Task AddOrRestoreAsync_RevivesSoftDeletedRow_AndUpdatesFields()
        {
            await using var context = TestContextFactory.CreateContext(nameof(AddOrRestoreAsync_RevivesSoftDeletedRow_AndUpdatesFields));
            await TestContextFactory.SeedActiveSemesterAsync(context);
            var dept = new Department { Code = "T", Name = "Test" };
            context.Departments.Add(dept);
            await context.SaveChangesAsync();
            var repo = new InstructorRepository(context);

            // Step 1: create instructor with email "x@y.com"
            var first = await repo.AddOrRestoreAsync(
                new Instructor { Title = "Dr.", FirstName = "Old", LastName = "Name", Email = "x@y.com", DepartmentId = dept.Id, IsActive = true },
                e => e.Email == "x@y.com");
            var firstId = first.Id;
            Assert.NotEqual(0, firstId);

            // Step 2: soft-delete it
            await repo.DeleteAsync(firstId);

            // Step 3: try to create AGAIN with the SAME email but updated fields — should restore in place
            var revived = await repo.AddOrRestoreAsync(
                new Instructor { Title = "Prof.", FirstName = "New", LastName = "Name", Email = "x@y.com", DepartmentId = dept.Id, IsActive = true },
                e => e.Email == "x@y.com");

            // Same row id (revived in place — no duplicate key explosion)
            Assert.Equal(firstId, revived.Id);
            Assert.False(revived.IsDeleted);
            // Updated fields propagated
            Assert.Equal("Prof.", revived.Title);
            Assert.Equal("New", revived.FirstName);

            // Single physical row (no leftover)
            var allPhysical = await context.Set<Instructor>()
                .IgnoreQueryFilters()
                .Where(i => i.Email == "x@y.com")
                .ToListAsync();
            Assert.Single(allPhysical);
            Assert.False(allPhysical[0].IsDeleted);
        }

        [Fact]
        public async Task AddOrRestoreAsync_ThrowsOnActiveDuplicate()
        {
            await using var context = TestContextFactory.CreateContext(nameof(AddOrRestoreAsync_ThrowsOnActiveDuplicate));
            await TestContextFactory.SeedActiveSemesterAsync(context);
            var dept = new Department { Code = "T", Name = "Test" };
            context.Departments.Add(dept);
            await context.SaveChangesAsync();
            var repo = new InstructorRepository(context);

            await repo.AddOrRestoreAsync(
                new Instructor { Title = "Dr.", FirstName = "A", LastName = "B", Email = "dup@y.com", DepartmentId = dept.Id, IsActive = true },
                e => e.Email == "dup@y.com");

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                repo.AddOrRestoreAsync(
                    new Instructor { Title = "Dr.", FirstName = "C", LastName = "D", Email = "dup@y.com", DepartmentId = dept.Id, IsActive = true },
                    e => e.Email == "dup@y.com"));

            Assert.Contains("already exists", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task ReplaceAvailabilityAsync_EmptyPayload_ClearsAllRows()
        {
            await using var context = TestContextFactory.CreateContext(nameof(ReplaceAvailabilityAsync_EmptyPayload_ClearsAllRows));
            var (instrId, slotId, semId) = await SeedAsync(context);
            var repo = new InstructorRepository(context);

            await repo.ReplaceAvailabilityAsync(instrId, new[]
            {
                new InstructorAvailability { InstructorId = instrId, TimeSlotId = slotId, SemesterId = semId, Status = AvailabilityStatus.Unavailable }
            });

            await repo.ReplaceAvailabilityAsync(instrId, Array.Empty<InstructorAvailability>());

            var allPhysical = await context.Set<InstructorAvailability>()
                .IgnoreQueryFilters()
                .Where(a => a.InstructorId == instrId)
                .ToListAsync();
            Assert.Empty(allPhysical);
        }
    }
}
