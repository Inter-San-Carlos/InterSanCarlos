using Microsoft.AspNetCore.Authorization;

namespace InterSanCarlos.Infrastructure.Authorization;

[AttributeUsage(
    AttributeTargets.Class | AttributeTargets.Method,
    AllowMultiple = true,
    Inherited = true)]
public sealed class HasPermissionAttribute : AuthorizeAttribute
{
    public HasPermissionAttribute(string permissionCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(permissionCode);
        Policy = PermissionAuthorizationPolicyProvider.BuildPolicyName(
            permissionCode);
    }
}
