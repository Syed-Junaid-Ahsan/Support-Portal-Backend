using TeknolojeSP.DTOs.AuditLogDTO;
using TeknolojeSP.DTOs.Common;
using TeknolojeSP.Enums;
using TeknolojeSP.Models;
using TeknolojeSP.Repositories;
using DeviceDetectorNET;
using DeviceDetectorNET.Class;
using DeviceDetectorNET.Parser;
using Microsoft.AspNetCore.Http;


namespace TeknolojeSP.Services {
    public interface IAuditLogger {
        Task LogAsync(
            AuditAction action,
            EntityType entityType,
            bool isSuccess,
            int? entityId = null,
            string details = null,
            int? userId = null,
            int? sessionId = null);

        Task<PagedResult<AuditLogDTO>> GetAllLogsAsync(AuditLogFilterRequestDTO request);
    }
    public class AuditLogger : IAuditLogger {

        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IAuditLogRepository _auditLogRepository;
        private readonly IUserContextService _userContextService;

        public AuditLogger(
            IHttpContextAccessor httpContextAccessor,
            IAuditLogRepository auditLogRepository,
            IUserContextService userContextService) {
            _httpContextAccessor = httpContextAccessor;
            _auditLogRepository = auditLogRepository;
            _userContextService = userContextService;
        }

        public async Task LogAsync(
               AuditAction action,
               EntityType entityType,
               bool isSuccess,
               int? entityId = null,
               string details = null,
               int? userId = null,
               int? sessionId = null) {

            var context = _httpContextAccessor.HttpContext;

            int? parsedUserId = userId;
            if(parsedUserId == null && int.TryParse(_userContextService.GetUserId(), out var uid))
                parsedUserId = uid;

            int? parsedSessionId = sessionId;
            if(parsedSessionId == null && int.TryParse(_userContextService.GetSessionId(), out var sid))
                parsedSessionId = sid;

            var userAgent = context?.Request.Headers["User-Agent"].ToString();
            var dd = new DeviceDetector(userAgent);
            dd.Parse();

            var log = new AuditLog
            {
                Action = action.ToString(),
                EntityType = entityType.ToString(),
                EntityId = entityId,
                Details = details,
                UserId = parsedUserId,
                SessionId = parsedSessionId,
                Ipaddress = context?.Connection?.RemoteIpAddress?.ToString(),
                UserAgent = userAgent,
                DeviceType = dd?.GetDeviceName() ?? "Unknown",
                Client = dd?.GetClient()?.Match?.Name ?? "Unknown",
                Os = dd?.GetOs()?.Match?.Name ?? "Unknown",
                Timestamp = DateTimeOffset.UtcNow,
                IsSuccess = isSuccess
            };

            try {
                await _auditLogRepository.AddAsync(log);
            }
            catch(Exception ex) {

            }

        }

        public async Task<PagedResult<AuditLogDTO>> GetAllLogsAsync(AuditLogFilterRequestDTO request) {

            var (logs, totalCount) = await _auditLogRepository.GetFilteredAsync(request);

            var dtoList = logs.Select(log => new AuditLogDTO
            {
                Id = log.Id,
                Action = log.Action,
                EntityType = log.EntityType,
                EntityId = log.EntityId,
                Details = log?.Details,
                UserId = log?.UserId,
                Email = log?.User?.Email,
                SessionId = log?.SessionId,
                Client= log?.Client,
                Os = log?.Os,
                DeviceType = log?.DeviceType,
                IpAddress = log?.Ipaddress,
                Timestamp = log.Timestamp,
                IsSuccess = log.IsSuccess
            });

            return new PagedResult<AuditLogDTO>
            {
                Items = dtoList,
                TotalCount = totalCount,
                PageNumber = request.PageNumber,
                PageSize = request.PageSize
            };

        }


    }

}
