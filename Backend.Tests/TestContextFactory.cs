using Entities;
using Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Repositories.Data;

namespace Backend.Tests
{
    internal static class TestContextFactory
    {
        public static AppDbContext CreateContext(string databaseName)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName)
                .Options;

            return new AppDbContext(options);
        }

        public static async Task<int> SeedActiveSemesterAsync(AppDbContext context)
        {
            var semester = new Semester
            {
                Year = 2026,
                Period = SemesterPeriod.Spring,
                Name = "2026 Spring",
                IsActive = true
            };

            context.Semesters.Add(semester);
            await context.SaveChangesAsync();
            return semester.Id;
        }
    }
}
