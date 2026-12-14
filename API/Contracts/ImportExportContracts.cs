using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace API.Contracts
{
    public class ImportFileRequest
    {
        [Required]
        public IFormFile File { get; set; } = default!;
    }

    public record ImportValidationContract(
        string Entity,
        int RowCount,
        int ErrorCount,
        IEnumerable<string> Errors,
        IEnumerable<IDictionary<string, string>> Preview
    );
}
