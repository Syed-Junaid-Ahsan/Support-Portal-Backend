using System.Security.Claims;

namespace TeknolojeSP.Services
{
    public interface IUserContextService
    {
        string? GetUserId();
        string GetUserRole();
        string? GetSessionId();

    }
    public class UserContextService : IUserContextService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public UserContextService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public string? GetUserId()
        {
            var id = _httpContextAccessor.HttpContext?.User.FindFirst("uid")?.Value;
            return string.IsNullOrEmpty(id) ? null : id;
        }

        public string? GetSessionId() {
            var id = _httpContextAccessor.HttpContext?.User.FindFirst("sid")?.Value;
            return string.IsNullOrEmpty(id) ? null : id;
        }

        public string GetUserRole()
        {
            return _httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;
        }
    }
}
