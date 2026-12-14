using API.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api")]
    // Toplu içe/dışa aktarma bölüm-scope uygulamaz ({entity} serbest); bir DC başka bölümün
    // verisini export/import edebiliyordu. Cross-dept sızıntıyı kapatmak için yalnız Root/SuperAdmin.
    // (DC'ye bölüm-scoped import/export gerekirse ImportExportService'e actorDepartmentId threading
    // ayrı bir iş kalemidir — şimdilik admin-only.)
    [Authorize(Policy = "RequireAdmin")]
    public class ImportExportController : ControllerBase
    {
        private readonly IImportExportService _service;

        public ImportExportController(IImportExportService service)
        {
            _service = service;
        }

        [HttpGet("import/template/{entity}")]
        public async Task<IActionResult> GetTemplate(string entity, [FromQuery] string format = "csv")
        {
            var file = await _service.GetTemplateAsync(entity, format);
            return File(file.Content, file.ContentType, file.FileName);
        }

        [HttpPost("import/validate/{entity}")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<ImportValidationContract>> Validate(string entity, [FromForm] ImportFileRequest request)
        {
            var result = await _service.ValidateAsync(entity, request.File);
            return Ok(ToContract(result));
        }

        [HttpPost("import/confirm/{entity}")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<ImportValidationContract>> Confirm(string entity, [FromForm] ImportFileRequest request)
        {
            var result = await _service.ImportAsync(entity, request.File);
            return Ok(ToContract(result));
        }

        [HttpGet("export/{entity}")]
        public async Task<IActionResult> Export(string entity, [FromQuery] string format = "csv")
        {
            var file = await _service.ExportAsync(entity, format);
            return File(file.Content, file.ContentType, file.FileName);
        }

        private static ImportValidationContract ToContract(global::Services.Models.ImportValidationResultModel model)
        {
            return new ImportValidationContract(model.Entity, model.RowCount, model.ErrorCount, model.Errors, model.Preview.Select(x => x.Values));
        }
    }
}
