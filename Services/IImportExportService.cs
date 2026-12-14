using Microsoft.AspNetCore.Http;
using Services.Models;

namespace Services
{
    public interface IImportExportService
    {
        Task<ImportValidationResultModel> ValidateAsync(string entity, IFormFile file, CancellationToken cancellationToken = default);
        Task<ImportValidationResultModel> ImportAsync(string entity, IFormFile file, CancellationToken cancellationToken = default);
        Task<(byte[] Content, string ContentType, string FileName)> ExportAsync(string entity, string format, CancellationToken cancellationToken = default);
        Task<(byte[] Content, string ContentType, string FileName)> GetTemplateAsync(string entity, string format, CancellationToken cancellationToken = default);
    }
}
