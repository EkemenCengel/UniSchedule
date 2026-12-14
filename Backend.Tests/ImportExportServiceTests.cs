using System.Text;
using Microsoft.AspNetCore.Http;
using Services;

namespace Backend.Tests
{
    public class ImportExportServiceTests
    {
        [Fact]
        public async Task ValidateAsync_ReturnsUnknownSemesterError_ForInvalidOfferingImport()
        {
            await using var context = TestContextFactory.CreateContext(nameof(ValidateAsync_ReturnsUnknownSemesterError_ForInvalidOfferingImport));
            await TestContextFactory.SeedActiveSemesterAsync(context);

            var service = new ImportExportService(context);
            var content = "courseCode,instructorEmail,studentGroupCode,semesterName,weeklySessionCount,sessionDurationSlots,requiredRoomType,mustBeConsecutive\n" +
                          "CENG101,ada@test.local,CENG1A,Missing Semester,2,1,Classroom,false";
            var bytes = Encoding.UTF8.GetBytes(content);
            await using var stream = new MemoryStream(bytes);
            IFormFile file = new FormFile(stream, 0, bytes.Length, "file", "offerings.csv");

            var result = await service.ValidateAsync("offerings", file);

            Assert.True(result.ErrorCount > 0);
            Assert.Contains(result.Errors, error => error.Contains("Unknown semester", StringComparison.OrdinalIgnoreCase));
        }
    }
}
