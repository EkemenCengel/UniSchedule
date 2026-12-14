using System.Collections.Generic;

namespace Services.Models
{
    public class ImportPreviewRowModel
    {
        public IDictionary<string, string> Values { get; set; } = new Dictionary<string, string>();
    }

    public class ImportValidationResultModel
    {
        public string Entity { get; set; } = string.Empty;
        public int RowCount { get; set; }
        public int ErrorCount => Errors.Count;
        public List<string> Errors { get; set; } = new();
        public List<ImportPreviewRowModel> Preview { get; set; } = new();
    }
}
