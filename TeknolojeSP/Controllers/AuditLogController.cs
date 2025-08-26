using TeknolojeSP.DTOs.AuditLogDTO;
using TeknolojeSP.Enums;
using TeknolojeSP.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace TeknolojeSP.Controllers {
    [Route("api/[controller]")]
    [ApiController]
    public class AuditLogController : ControllerBase {
        private readonly IAuditLogger _auditLogger;

        public AuditLogController(IAuditLogger auditLogger) {
            _auditLogger = auditLogger;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] AuditLogFilterRequestDTO request) {
            var result = await _auditLogger.GetAllLogsAsync(request);   
            return Ok(result);
        }

        [HttpGet("actions")]
        public ActionResult<IEnumerable<string>> GetAuditActions() {
            var result = Enum.GetNames(typeof(AuditAction));
            return Ok(result);
        }

        [HttpGet("entity-types")]
        public ActionResult<IEnumerable<string>> GetEntityTypes() {
            var result = Enum.GetNames(typeof(EntityType));
            return Ok(result);
        }
    }
}
