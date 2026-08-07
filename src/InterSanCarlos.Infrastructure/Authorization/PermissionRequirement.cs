using Microsoft.AspNetCore.Authorization;

namespace InterSanCarlos.Infrastructure.Authorization;

public sealed record PermissionRequirement(string PermissionCode)
    : IAuthorizationRequirement;
