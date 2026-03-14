using Microsoft.AspNetCore.Mvc;
using WebCode.Application.Abstractions;
using WebCode.Application.DTO;

namespace WebCode.API.Controllers
{
    [ApiController]
    [Route("api/run")]
    public class RunController : ControllerBase
    {
        private readonly IKuberService _kuberService; 
        public RunController(IKuberService kuberService)
        {
            _kuberService = kuberService;
        }

        [HttpPost]
        public async Task<IActionResult> RunCode(RunRequest request, CancellationToken cancellationToken)
        {
            var result = await _kuberService.RunPodAsync(request, cancellationToken);

            return Ok(result);
        }
    }
}
