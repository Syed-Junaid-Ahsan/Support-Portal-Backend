//using Microsoft.AspNetCore.Authorization;
//using System.Linq;
//using System.Threading.Tasks;
//using TeknolojeSP.Models;

//namespace TeknolojeSP.Authorization {
//    public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement> {
//        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement) {
//            var permissions = context.User.FindAll("permission").Select(c => c.Value);

//            if(permissions.Contains("*") || permissions.Contains(requirement.Permission)) {
//                context.Succeed(requirement);
//            }
//            return Task.CompletedTask;
//        }
//    }
//}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TeknolojeSP.Models;

namespace TeknolojeSP.Authorization
{
    public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
    {
        private readonly AppDbContext _dbContext;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public PermissionAuthorizationHandler(AppDbContext dbContext, IHttpContextAccessor httpContextAccessor)
        {
            _dbContext = dbContext;
            _httpContextAccessor = httpContextAccessor;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
        {
            var userIdStr = context.User.FindFirst("uid")?.Value;

            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
                return;

            if (requirement.Permission == "profile.view")
            {
                context.Succeed(requirement);
                return;
            }

            var user = await _dbContext.Users
                .Include(u => u.Role)
                    .ThenInclude(r => r.Permissions)
                .FirstOrDefaultAsync(u => u.Id == userId && u.DeletedAt == null);

            if (user == null || user.Role == null)
                return;

            var hasPermission = user.Role.Permissions.Any(p => p.Name == requirement.Permission || p.Name == "*");

            if (hasPermission)
            {
                context.Succeed(requirement);
            }
            else
            {
                var httpContext = _httpContextAccessor.HttpContext;
                if (httpContext != null)
                {
                    httpContext.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await httpContext.Response.WriteAsync("Forbidden: You don't have required permission.");
                }

                context.Fail();
            }
        }
    }
}
