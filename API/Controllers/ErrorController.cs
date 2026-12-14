using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    [AllowAnonymous]
    [ApiExplorerSettings(IgnoreApi = true)]
    public class ErrorController : ControllerBase
    {
        private readonly IHostEnvironment _env;

        public ErrorController(IHostEnvironment env)
        {
            _env = env;
        }

        [Route("/error")]
        public ActionResult ProblemEndpoint()
        {
            var feature = HttpContext.Features.Get<IExceptionHandlerFeature>();
            var ex = feature?.Error;
            return Problem(title: "Beklenmeyen hata", detail: _env.IsDevelopment() ? ex?.ToString() : null);
        }
    }
}
