using Microsoft.AspNetCore.Authorization;

namespace TeknolojeSP.Authorization {
    public class PermissionPolicyProvider : IAuthorizationPolicyProvider {
        private const string POLICY_PREFIX = "Permission:";

        public Task<AuthorizationPolicy> GetPolicyAsync(string policyName) {
            if(policyName.StartsWith(POLICY_PREFIX, StringComparison.OrdinalIgnoreCase)) {
                var permission = policyName.Substring(POLICY_PREFIX.Length);

                var policy = new AuthorizationPolicyBuilder()
                    .AddRequirements(new PermissionRequirement(permission))
                    .Build();

                return Task.FromResult(policy);
            }

            return Task.FromResult<AuthorizationPolicy>(null);
        }

        public Task<AuthorizationPolicy> GetDefaultPolicyAsync() =>
            Task.FromResult(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        public Task<AuthorizationPolicy> GetFallbackPolicyAsync() =>
            Task.FromResult<AuthorizationPolicy>(null);
    }
}
