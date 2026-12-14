using Entities;
using Repositories.Data;
using Services;

namespace Backend.Tests
{
    public class ReportServiceTests
    {
        [Fact]
        public async Task GetDashboardAsync_ReturnsSeededEntityCounts()
        {
            await using var context = TestContextFactory.CreateContext(nameof(GetDashboardAsync_ReturnsSeededEntityCounts));
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);

            context.Departments.Add(new Department { Code = "CENG", Name = "Computer Engineering", Faculty = "Engineering" });
            context.Rooms.Add(new Room { Code = "A101", Name = "A101", Capacity = 50, Building = "A" });
            await context.SaveChangesAsync();

            var department = context.Departments.Single();
            context.Courses.Add(new Course { Code = "CENG101", Name = "Programming", DepartmentId = department.Id });
            context.Instructors.Add(new Instructor { FirstName = "Ada", LastName = "Lovelace", Email = "ada@test.local", DepartmentId = department.Id });
            context.StudentGroups.Add(new StudentGroup { Code = "CENG1A", Name = "CENG 1A", Year = 1, StudentCount = 40, DepartmentId = department.Id });
            await context.SaveChangesAsync();

            var course = context.Courses.Single();
            var instructor = context.Instructors.Single();
            var group = context.StudentGroups.Single();
            context.Offerings.Add(new Offering
            {
                CourseId = course.Id,
                InstructorId = instructor.Id,
                StudentGroupId = group.Id,
                SemesterId = semesterId,
                WeeklySessionCount = 2,
                SessionDurationSlots = 1
            });
            await context.SaveChangesAsync();

            var scheduleService = new ScheduleService(context, new ActivityLogService(context));
            var reportService = new ReportService(context, scheduleService);

            var dashboard = await reportService.GetDashboardAsync(semesterId);

            Assert.Equal("2026 Spring", dashboard.ActiveSemesterName);
            Assert.Equal(1, dashboard.DepartmentCount);
            Assert.Equal(1, dashboard.CourseCount);
            Assert.Equal(1, dashboard.InstructorCount);
            Assert.Equal(1, dashboard.RoomCount);
            Assert.Equal(1, dashboard.OfferingCount);
        }
    }
}
