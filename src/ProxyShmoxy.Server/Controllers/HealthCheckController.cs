using Microsoft.AspNetCore.Mvc;
using System.Linq;

namespace ProxyShmoxy.Server.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class HealthCheckController : ControllerBase
    {
        [HttpGet("/")]
        public string Get()
        {
            return string.Join("\n", DebugLogger.GetLogs());
        }
    }
}
