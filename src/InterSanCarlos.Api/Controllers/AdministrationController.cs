using System.Security.Claims;
using InterSanCarlos.Application.Features.Administration.Interfaces;
using InterSanCarlos.Application.Features.Administration.Models;
using InterSanCarlos.Application.Features.Authentication.Models;
using InterSanCarlos.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InterSanCarlos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AdministrationController : ControllerBase
{
    private const string DeviceFingerprintHeader = "X-Device-Fingerprint";
    private const string CorrelationIdHeader = "X-Correlation-ID";

    private readonly IAdministrationService _administrationService;

    public AdministrationController(
        IAdministrationService administrationService)
    {
        _administrationService = administrationService;
    }

    [HttpGet("users")]
    [HasPermission("users.view")]
    public async Task<ActionResult<IReadOnlyCollection<AdminUserSummaryResponse>>>
        GetUsers(CancellationToken cancellationToken)
    {
        var users = await _administrationService.GetUsersAsync(
            cancellationToken);

        return Ok(users);
    }

    [HttpGet("users/mfa-compliance")]
    [HasPermission("users.view")]
    public async Task<ActionResult<IReadOnlyCollection<MfaComplianceResponse>>>
        GetPrivilegedMfaCompliance(CancellationToken cancellationToken)
    {
        var users = await _administrationService
            .GetPrivilegedMfaComplianceAsync(cancellationToken);

        return Ok(users);
    }

    [HttpGet("users/search")]
    [HasPermission("users.view")]
    public async Task<ActionResult<AdminUserPageResponse>> SearchUsers(
        [FromQuery] AdminUserSearchRequest request,
        CancellationToken cancellationToken)
    {
        var users = await _administrationService.SearchUsersAsync(
            request,
            cancellationToken);

        return Ok(users);
    }

    [HttpGet("users/{userId:guid}")]
    [HasPermission("users.view")]
    public async Task<ActionResult<AdminUserDetailResponse>> GetUser(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await _administrationService.GetUserAsync(
            userId,
            cancellationToken);

        return user is null ? NotFound() : Ok(user);
    }

    [HttpPost("users")]
    [ValidateAntiForgeryToken]
    [HasPermission("users.create")]
    public async Task<ActionResult<AdminUserDetailResponse>> CreateUser(
        [FromBody] CreateAdminUserRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var createdUser = await _administrationService.CreateUserAsync(
                request,
                GetRequiredUserId(),
                BuildClientContext(),
                cancellationToken);

            return CreatedAtAction(
                nameof(GetUser),
                new { userId = createdUser.UserId },
                createdUser);
        }
        catch (InvalidOperationException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "No fue posible crear el usuario",
                detail: exception.Message);
        }
    }

    [HttpPut("users/{userId:guid}")]
    [ValidateAntiForgeryToken]
    [HasPermission("users.update")]
    public async Task<ActionResult<AdminUserDetailResponse>> UpdateUser(
        Guid userId,
        [FromBody] UpdateAdminUserRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updatedUser = await _administrationService.UpdateUserAsync(
                userId,
                request,
                GetRequiredUserId(),
                BuildClientContext(),
                cancellationToken);

            return Ok(updatedUser);
        }
        catch (KeyNotFoundException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Usuario no encontrado",
                detail: exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "No fue posible actualizar el usuario",
                detail: exception.Message);
        }
    }

    [HttpDelete("users/{userId:guid}")]
    [ValidateAntiForgeryToken]
    [HasPermission("users.delete")]
    public async Task<IActionResult> DeleteUser(
        Guid userId,
        CancellationToken cancellationToken)
    {
        try
        {
            await _administrationService.DeleteUserAsync(
                userId,
                GetRequiredUserId(),
                BuildClientContext(),
                cancellationToken);

            return NoContent();
        }
        catch (KeyNotFoundException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Usuario no encontrado",
                detail: exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "No fue posible eliminar el usuario",
                detail: exception.Message);
        }
    }

    [HttpGet("roles")]
    [HasPermission("roles.view")]
    public async Task<ActionResult<IReadOnlyCollection<AdminRoleResponse>>>
        GetRoles(CancellationToken cancellationToken)
    {
        var roles = await _administrationService.GetRolesAsync(
            cancellationToken);

        return Ok(roles);
    }

    [HttpGet("roles/{roleId:guid}")]
    [HasPermission("roles.view")]
    public async Task<ActionResult<AdminRoleResponse>> GetRole(
        Guid roleId,
        CancellationToken cancellationToken)
    {
        var role = await _administrationService.GetRoleAsync(
            roleId,
            cancellationToken);

        return role is null ? NotFound() : Ok(role);
    }

    [HttpPost("roles")]
    [ValidateAntiForgeryToken]
    [HasPermission("roles.create")]
    [HasPermission("permissions.assign")]
    public async Task<ActionResult<AdminRoleResponse>> CreateRole(
        [FromBody] CreateRoleRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var role = await _administrationService.CreateRoleAsync(
                request,
                GetRequiredUserId(),
                BuildClientContext(),
                cancellationToken);

            return CreatedAtAction(
                nameof(GetRole),
                new { roleId = role.RoleId },
                role);
        }
        catch (InvalidOperationException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "No fue posible crear el rol",
                detail: exception.Message);
        }
    }

    [HttpPut("roles/{roleId:guid}")]
    [ValidateAntiForgeryToken]
    [HasPermission("roles.update")]
    [HasPermission("permissions.assign")]
    public async Task<ActionResult<AdminRoleResponse>> UpdateRole(
        Guid roleId,
        [FromBody] UpdateRoleRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var role = await _administrationService.UpdateRoleAsync(
                roleId,
                request,
                GetRequiredUserId(),
                BuildClientContext(),
                cancellationToken);

            return Ok(role);
        }
        catch (KeyNotFoundException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Rol no encontrado",
                detail: exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "No fue posible actualizar el rol",
                detail: exception.Message);
        }
    }

    [HttpDelete("roles/{roleId:guid}")]
    [ValidateAntiForgeryToken]
    [HasPermission("roles.delete")]
    public async Task<IActionResult> DeleteRole(
        Guid roleId,
        CancellationToken cancellationToken)
    {
        try
        {
            await _administrationService.DeleteRoleAsync(
                roleId,
                GetRequiredUserId(),
                BuildClientContext(),
                cancellationToken);

            return NoContent();
        }
        catch (KeyNotFoundException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Rol no encontrado",
                detail: exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "No fue posible eliminar el rol",
                detail: exception.Message);
        }
    }

    [HttpGet("permissions")]
    [HasPermission("permissions.view")]
    public async Task<ActionResult<IReadOnlyCollection<PermissionGroupResponse>>>
        GetPermissions(CancellationToken cancellationToken)
    {
        var permissions = await _administrationService.GetPermissionCatalogAsync(
            cancellationToken);

        return Ok(permissions);
    }

    [HttpGet("audit/recent")]
    [HasPermission("audit.view")]
    public async Task<ActionResult<IReadOnlyCollection<AuditEntryResponse>>>
        GetRecentAuditEntries(
            [FromQuery] int take = 50,
            CancellationToken cancellationToken = default)
    {
        var entries = await _administrationService.GetRecentAuditEntriesAsync(
            take,
            cancellationToken);

        return Ok(entries);
    }

    [HttpGet("audit")]
    [HasPermission("audit.view")]
    public async Task<ActionResult<AuditPageResponse>> SearchAuditEntries(
        [FromQuery] AuditSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        var entries = await _administrationService.SearchAuditEntriesAsync(
            request,
            cancellationToken);

        return Ok(entries);
    }

    [HttpGet("audit/export")]
    [HasPermission("audit.export")]
    public async Task<IActionResult> ExportAuditEntries(
        [FromQuery] AuditSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        var export = await _administrationService.ExportAuditEntriesAsync(
            request,
            cancellationToken);

        return File(
            export.Content,
            "text/csv; charset=utf-8",
            export.FileName);
    }

    private LoginClientContext BuildClientContext()
    {
        var correlationId = ResolveCorrelationId();
        Response.Headers[CorrelationIdHeader] = correlationId.ToString();

        return new LoginClientContext(
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers["User-Agent"].ToString(),
            Request.Headers[DeviceFingerprintHeader].ToString(),
            correlationId);
    }

    private Guid ResolveCorrelationId()
    {
        return Request.Headers.TryGetValue(
                   CorrelationIdHeader,
                   out var value) &&
               Guid.TryParse(value.ToString(), out var correlationId)
            ? correlationId
            : Guid.NewGuid();
    }

    private Guid GetRequiredUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(value, out var userId))
        {
            throw new UnauthorizedAccessException(
                "La identidad autenticada no contiene un usuario valido.");
        }

        return userId;
    }
}
