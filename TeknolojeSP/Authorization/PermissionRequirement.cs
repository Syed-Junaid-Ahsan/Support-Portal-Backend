using Microsoft.AspNetCore.Authorization;

namespace TeknolojeSP.Authorization {
    public class PermissionRequirement : IAuthorizationRequirement {
        public string Permission { get; }

        public PermissionRequirement(string permission) {
            Permission = permission;
        }
    }
}
