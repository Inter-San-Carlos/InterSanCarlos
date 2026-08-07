using InterSanCarlos.Application.Features.Administration.Models;
using InterSanCarlos.Application.Features.Authentication.Models;

namespace InterSanCarlos.Application.Features.Administration.Interfaces;

public interface IAdministrationService
{
    Task<IReadOnlyCollection<AdminUserSummaryResponse>> GetUsersAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<MfaComplianceResponse>>
        GetPrivilegedMfaComplianceAsync(
            CancellationToken cancellationToken = default);

    Task<AdminUserPageResponse> SearchUsersAsync(
        AdminUserSearchRequest request,
        CancellationToken cancellationToken = default);

    Task<AdminUserDetailResponse?> GetUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<AdminUserDetailResponse> CreateUserAsync(
        CreateAdminUserRequest request,
        Guid actorUserId,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);

    Task<AdminUserDetailResponse> UpdateUserAsync(
        Guid userId,
        UpdateAdminUserRequest request,
        Guid actorUserId,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);

    Task DeleteUserAsync(
        Guid userId,
        Guid actorUserId,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<AdminRoleResponse>> GetRolesAsync(
        CancellationToken cancellationToken = default);

    Task<AdminRoleResponse?> GetRoleAsync(
        Guid roleId,
        CancellationToken cancellationToken = default);

    Task<AdminRoleResponse> CreateRoleAsync(
        CreateRoleRequest request,
        Guid actorUserId,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);

    Task<AdminRoleResponse> UpdateRoleAsync(
        Guid roleId,
        UpdateRoleRequest request,
        Guid actorUserId,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);

    Task DeleteRoleAsync(
        Guid roleId,
        Guid actorUserId,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<PermissionGroupResponse>>
        GetPermissionCatalogAsync(
            CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<AuditEntryResponse>> GetRecentAuditEntriesAsync(
        int take,
        CancellationToken cancellationToken = default);

    Task<AuditPageResponse> SearchAuditEntriesAsync(
        AuditSearchRequest request,
        CancellationToken cancellationToken = default);

    Task<AuditExportResponse> ExportAuditEntriesAsync(
        AuditSearchRequest request,
        CancellationToken cancellationToken = default);
}
