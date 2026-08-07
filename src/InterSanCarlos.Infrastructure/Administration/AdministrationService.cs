using System.Globalization;
using System.Text;
using System.Text.Json;
using InterSanCarlos.Application.Features.Administration.Interfaces;
using InterSanCarlos.Application.Features.Administration.Models;
using InterSanCarlos.Application.Features.Authentication.Models;
using InterSanCarlos.Domain.Entities.People;
using InterSanCarlos.Domain.Entities.Security;
using InterSanCarlos.Domain.Enums;
using InterSanCarlos.Infrastructure.Audit;
using InterSanCarlos.Infrastructure.Authentication;
using InterSanCarlos.Infrastructure.Email;
using InterSanCarlos.Infrastructure.Identity;
using InterSanCarlos.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InterSanCarlos.Infrastructure.Administration;

public sealed class AdministrationService : IAdministrationService
{
    private const int AuditExportLimit = 50_000;
    private static readonly JsonSerializerOptions AuditSerializerOptions =
        new(JsonSerializerDefaults.Web);

    private readonly InterSanCarlosDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly AuditLogService _auditLogService;
    private readonly IAccountEmailSender _emailSender;
    private readonly LocalRegistrationOptions _localRegistrationOptions;
    private readonly MfaPolicyOptions _mfaPolicyOptions;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<AdministrationService> _logger;

    public AdministrationService(
        InterSanCarlosDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        AuditLogService auditLogService,
        IAccountEmailSender emailSender,
        IOptions<LocalRegistrationOptions> localRegistrationOptions,
        IOptions<MfaPolicyOptions> mfaPolicyOptions,
        IHttpContextAccessor httpContextAccessor,
        ILogger<AdministrationService> logger)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _roleManager = roleManager;
        _auditLogService = auditLogService;
        _emailSender = emailSender;
        _localRegistrationOptions = localRegistrationOptions.Value;
        _mfaPolicyOptions = mfaPolicyOptions.Value;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<AdminUserSummaryResponse>> GetUsersAsync(
        CancellationToken cancellationToken = default)
    {
        var users = await _dbContext.Users
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Include(user => user.Person)
            .Where(user => !user.Person.IsDeleted)
            .OrderBy(user => user.Person.FirstName)
            .ThenBy(user => user.Person.LastName1)
            .ToListAsync(cancellationToken);

        var roleLookup = await BuildRoleLookupAsync(cancellationToken);
        var sessionCounts = await BuildSessionCountLookupAsync(cancellationToken);

        return users
            .Select(user => new AdminUserSummaryResponse(
                user.Id,
                user.PersonId,
                user.Email ?? string.Empty,
                BuildFullName(user.Person),
                user.Person.Identification,
                user.IsActive && user.Person.IsActive && !user.Person.IsDeleted,
                user.Person.IsDeleted,
                user.EmailConfirmed,
                user.CreatedAtUtc,
                user.LastLoginAtUtc,
                sessionCounts.GetValueOrDefault(user.Id),
                roleLookup.GetValueOrDefault(user.Id) ?? []))
            .ToArray();
    }

    public async Task<IReadOnlyCollection<MfaComplianceResponse>>
        GetPrivilegedMfaComplianceAsync(
            CancellationToken cancellationToken = default)
    {
        var users = await _dbContext.Users
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Include(user => user.Person)
            .Where(user => !user.Person.IsDeleted)
            .OrderBy(user => user.Email)
            .ToListAsync(cancellationToken);
        var roleLookup = await BuildRoleLookupAsync(cancellationToken);

        return users
            .Select(user => new
            {
                User = user,
                PrivilegedRoles = (roleLookup.GetValueOrDefault(user.Id) ?? [])
                    .Where(_mfaPolicyOptions.IsRequiredRole)
                    .OrderBy(role => role)
                    .ToArray()
            })
            .Where(item => item.PrivilegedRoles.Length > 0)
            .Select(item => new MfaComplianceResponse(
                item.User.Id,
                item.User.Email ?? string.Empty,
                BuildFullName(item.User.Person),
                item.User.IsActive &&
                    item.User.Person.IsActive &&
                    !item.User.Person.IsDeleted,
                item.User.TwoFactorEnabled,
                item.User.TwoFactorEnabled,
                item.PrivilegedRoles))
            .ToArray();
    }

    public async Task<AdminUserPageResponse> SearchUsersAsync(
        AdminUserSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        var pageSize = Math.Clamp(request.PageSize, 10, 100);
        var query = _dbContext.Users
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Include(user => user.Person)
            .AsQueryable();

        var search = NormalizeOptional(request.Search);
        var status = request.Status.Trim().ToLowerInvariant();

        query = status == "deleted"
            ? query.Where(user => user.Person.IsDeleted)
            : query.Where(user => !user.Person.IsDeleted);

        if (search is not null)
        {
            var pattern = $"%{search}%";
            query = query.Where(user =>
                EF.Functions.Like(user.Email ?? string.Empty, pattern) ||
                EF.Functions.Like(user.Person.FirstName, pattern) ||
                EF.Functions.Like(user.Person.LastName1, pattern) ||
                EF.Functions.Like(user.Person.LastName2 ?? string.Empty, pattern) ||
                EF.Functions.Like(user.Person.Identification ?? string.Empty, pattern));
        }

        query = status switch
        {
            "active" => query.Where(user =>
                user.IsActive &&
                user.Person.IsActive &&
                !user.Person.IsDeleted),
            "inactive" => query.Where(user =>
                !user.IsActive ||
                !user.Person.IsActive),
            "pending_email" => query.Where(user => !user.EmailConfirmed),
            "no_login" => query.Where(user => user.LastLoginAtUtc == null),
            _ => query
        };

        var role = NormalizeOptional(request.Role);

        if (role is not null)
        {
            var userIdsWithRole = _dbContext.Set<IdentityUserRole<Guid>>()
                .AsNoTracking()
                .Join(
                    _dbContext.Roles.AsNoTracking(),
                    userRole => userRole.RoleId,
                    currentRole => currentRole.Id,
                    (userRole, currentRole) => new
                    {
                        userRole.UserId,
                        currentRole.Name
                    })
                .Where(item => item.Name == role)
                .Select(item => item.UserId);

            query = query.Where(user => userIdsWithRole.Contains(user.Id));
        }

        var descending = string.Equals(
            request.Direction,
            "desc",
            StringComparison.OrdinalIgnoreCase);

        query = request.Sort.Trim().ToLowerInvariant() switch
        {
            "created" => descending
                ? query.OrderByDescending(user => user.CreatedAtUtc)
                : query.OrderBy(user => user.CreatedAtUtc),
            "last_login" => descending
                ? query.OrderByDescending(user => user.LastLoginAtUtc)
                    .ThenBy(user => user.Person.FirstName)
                : query.OrderBy(user => user.LastLoginAtUtc)
                    .ThenBy(user => user.Person.FirstName),
            "email" => descending
                ? query.OrderByDescending(user => user.Email)
                : query.OrderBy(user => user.Email),
            _ => descending
                ? query.OrderByDescending(user => user.Person.FirstName)
                    .ThenByDescending(user => user.Person.LastName1)
                : query.OrderBy(user => user.Person.FirstName)
                    .ThenBy(user => user.Person.LastName1)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(
            totalCount / (double)pageSize));
        var page = Math.Clamp(request.Page, 1, totalPages);
        var users = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        var userIds = users.Select(user => user.Id).ToArray();

        Dictionary<Guid, string[]> roleLookup = userIds.Length == 0
            ? []
            : await _dbContext.Set<IdentityUserRole<Guid>>()
                .AsNoTracking()
                .Where(userRole => userIds.Contains(userRole.UserId))
                .Join(
                    _dbContext.Roles.AsNoTracking(),
                    userRole => userRole.RoleId,
                    currentRole => currentRole.Id,
                    (userRole, currentRole) => new
                    {
                        userRole.UserId,
                        currentRole.Name
                    })
                .Where(item => item.Name != null)
                .GroupBy(item => item.UserId)
                .ToDictionaryAsync(
                    group => group.Key,
                    group => group
                        .Select(item => item.Name!)
                        .OrderBy(name => name)
                        .ToArray(),
                    cancellationToken);

        var now = DateTimeOffset.UtcNow;
        Dictionary<Guid, int> sessionCounts = userIds.Length == 0
            ? []
            : await _dbContext.UserSessions
                .AsNoTracking()
                .Where(session =>
                    userIds.Contains(session.UserId) &&
                    session.RevokedAtUtc == null &&
                    session.ExpiresAtUtc > now)
                .GroupBy(session => session.UserId)
                .ToDictionaryAsync(
                    group => group.Key,
                    group => group.Count(),
                    cancellationToken);

        var items = users
            .Select(user => new AdminUserSummaryResponse(
                user.Id,
                user.PersonId,
                user.Email ?? string.Empty,
                BuildFullName(user.Person),
                user.Person.Identification,
                user.IsActive && user.Person.IsActive && !user.Person.IsDeleted,
                user.Person.IsDeleted,
                user.EmailConfirmed,
                user.CreatedAtUtc,
                user.LastLoginAtUtc,
                sessionCounts.GetValueOrDefault(user.Id),
                roleLookup.GetValueOrDefault(user.Id) ?? []))
            .ToArray();

        return new AdminUserPageResponse(
            items,
            totalCount,
            page,
            pageSize,
            totalPages);
    }

    public async Task<AdminUserDetailResponse?> GetUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .Include(currentUser => currentUser.Person)
            .SingleOrDefaultAsync(
                currentUser => currentUser.Id == userId,
                cancellationToken);

        if (user is null)
        {
            return null;
        }

        return await BuildAdminUserDetailAsync(user, cancellationToken);
    }

    public async Task<AdminUserDetailResponse> CreateUserAsync(
        CreateAdminUserRequest request,
        Guid actorUserId,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var requestedRoles = await ResolveRolesAsync(
            request.Roles,
            cancellationToken);

        if (requestedRoles.Any(role =>
                role.Name is not null &&
                _mfaPolicyOptions.IsRequiredRole(role.Name)))
        {
            throw new InvalidOperationException(
                "Crea la cuenta con un rol no privilegiado; despues del enrolamiento MFA podras asignar el rol privilegiado.");
        }
        var email = NormalizeRequired(request.Email);
        var normalizedEmail = _userManager.NormalizeEmail(email);
        var identification = NormalizeRequired(request.Identification);
        var identificationNormalized =
            NormalizeIdentification(identification);

        await EnsureEmailAvailableAsync(
            normalizedEmail,
            null,
            cancellationToken);
        await EnsureIdentificationAvailableAsync(
            identificationNormalized,
            null,
            cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var person = new Person
        {
            PersonId = Guid.NewGuid(),
            FirstName = NormalizeRequired(request.FirstName),
            LastName1 = NormalizeRequired(request.LastName1),
            LastName2 = NormalizeOptional(request.LastName2),
            Identification = identification,
            IdentificationNormalized = identificationNormalized,
            BirthDate = request.BirthDate,
            Email = email,
            Phone = NormalizeOptional(request.Phone),
            Nationality = NormalizeOptional(request.Nationality),
            Address = NormalizeOptional(request.Address),
            IsActive = request.IsActive,
            IsDeleted = false,
            CreatedAtUtc = now,
            CreatedByUserId = actorUserId
        };

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            PersonId = person.PersonId,
            Person = person,
            UserName = email,
            NormalizedUserName = _userManager.NormalizeName(email),
            Email = email,
            NormalizedEmail = normalizedEmail,
            EmailConfirmed = request.EmailConfirmed,
            IsActive = request.IsActive,
            LockoutEnabled = true,
            CreatedAtUtc = now
        };

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            _dbContext.People.Add(person);
            await _dbContext.SaveChangesAsync(cancellationToken);

            EnsureIdentitySuccess(
                await _userManager.CreateAsync(user, request.Password),
                "crear el usuario");

            EnsureIdentitySuccess(
                await _userManager.AddToRolesAsync(
                    user,
                    requestedRoles.Select(role => role.Name!).ToArray()),
                "asignar los roles del usuario");

            if (!request.EmailConfirmed)
            {
                var confirmationCode =
                    await _userManager.GenerateEmailConfirmationTokenAsync(
                        user);
                var confirmationUrl = BuildEmailConfirmationUrl(
                    user.Id,
                    confirmationCode);

                await _emailSender.SendEmailConfirmationAsync(
                    email,
                    BuildFullName(person),
                    confirmationUrl,
                    cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        await _auditLogService.LogAsync(
            actorUserId,
            "CreateUser",
            "Security",
            "Users",
            user.Id.ToString(),
            null,
            new
            {
                user.Id,
                user.Email,
                user.IsActive,
                user.EmailConfirmed,
                Roles = requestedRoles.Select(role => role.Name).ToArray()
            },
            clientContext,
            cancellationToken);

        _logger.LogInformation(
            "El usuario {UserId} fue creado por {ActorUserId}.",
            user.Id,
            actorUserId);

        return await BuildAdminUserDetailAsync(user, cancellationToken);
    }

    public async Task<AdminUserDetailResponse> UpdateUserAsync(
        Guid userId,
        UpdateAdminUserRequest request,
        Guid actorUserId,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .Include(currentUser => currentUser.Person)
            .SingleOrDefaultAsync(
                currentUser => currentUser.Id == userId,
                cancellationToken)
            ?? throw new KeyNotFoundException(
                "No se encontro el usuario solicitado.");

        var currentRoles = await _userManager.GetRolesAsync(user);
        var requestedRoles = await ResolveRolesAsync(
            request.Roles,
            cancellationToken);
        var requestedRoleNames = requestedRoles
            .Select(role => role.Name!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!user.TwoFactorEnabled &&
            requestedRoleNames.Any(_mfaPolicyOptions.IsRequiredRole))
        {
            throw new InvalidOperationException(
                "No se puede asignar un rol privilegiado hasta que el usuario active MFA.");
        }
        var email = NormalizeRequired(request.Email);
        var normalizedEmail = _userManager.NormalizeEmail(email);
        var identification = NormalizeRequired(request.Identification);
        var identificationNormalized =
            NormalizeIdentification(identification);

        if (actorUserId == userId && !request.IsActive)
        {
            throw new InvalidOperationException(
                "No puedes desactivar tu propio usuario.");
        }

        if (actorUserId == userId &&
            currentRoles.Contains(
                SystemRoles.SuperAdmin,
                StringComparer.OrdinalIgnoreCase) &&
            !requestedRoleNames.Contains(SystemRoles.SuperAdmin))
        {
            throw new InvalidOperationException(
                "No puedes quitarte a ti mismo el rol super_admin.");
        }

        if (currentRoles.Contains(
                SystemRoles.SuperAdmin,
                StringComparer.OrdinalIgnoreCase) &&
            (!request.IsActive ||
             !requestedRoleNames.Contains(SystemRoles.SuperAdmin)))
        {
            var otherSuperAdmins = await CountOtherSuperAdminsAsync(
                userId,
                cancellationToken);

            if (otherSuperAdmins == 0)
            {
                throw new InvalidOperationException(
                    "Debe existir al menos un superadministrador activo.");
            }
        }

        await EnsureEmailAvailableAsync(
            normalizedEmail,
            userId,
            cancellationToken);
        await EnsureIdentificationAvailableAsync(
            identificationNormalized,
            user.PersonId,
            cancellationToken);

        var oldValues = new
        {
            user.Email,
            user.IsActive,
            user.EmailConfirmed,
            user.Person.FirstName,
            user.Person.LastName1,
            user.Person.LastName2,
            user.Person.Identification,
            Roles = currentRoles.OrderBy(role => role).ToArray()
        };

        user.Email = email;
        user.NormalizedEmail = normalizedEmail;
        user.UserName = email;
        user.NormalizedUserName = _userManager.NormalizeName(email);
        user.EmailConfirmed = request.EmailConfirmed;
        user.IsActive = request.IsActive;
        user.UpdatedAtUtc = DateTimeOffset.UtcNow;

        user.Person.FirstName = NormalizeRequired(request.FirstName);
        user.Person.LastName1 = NormalizeRequired(request.LastName1);
        user.Person.LastName2 = NormalizeOptional(request.LastName2);
        user.Person.Identification = identification;
        user.Person.IdentificationNormalized = identificationNormalized;
        user.Person.BirthDate = request.BirthDate;
        user.Person.Email = email;
        user.Person.Phone = NormalizeOptional(request.Phone);
        user.Person.Nationality = NormalizeOptional(request.Nationality);
        user.Person.Address = NormalizeOptional(request.Address);
        user.Person.IsActive = request.IsActive;
        user.Person.UpdatedAtUtc = DateTimeOffset.UtcNow;
        user.Person.UpdatedByUserId = actorUserId;

        var rolesToRemove = currentRoles
            .Except(requestedRoleNames, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var rolesToAdd = requestedRoleNames
            .Except(currentRoles, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        EnsureIdentitySuccess(
            await _userManager.UpdateAsync(user),
            "actualizar el usuario");

        if (rolesToRemove.Length > 0)
        {
            EnsureIdentitySuccess(
                await _userManager.RemoveFromRolesAsync(
                    user,
                    rolesToRemove),
                "quitar roles del usuario");
        }

        if (rolesToAdd.Length > 0)
        {
            EnsureIdentitySuccess(
                await _userManager.AddToRolesAsync(
                    user,
                    rolesToAdd),
                "agregar roles al usuario");
        }

        var securityStateChanged =
            rolesToRemove.Length > 0 ||
            rolesToAdd.Length > 0 ||
            !request.IsActive;
        var revokedSessions = 0;

        if (securityStateChanged)
        {
            var now = DateTimeOffset.UtcNow;
            var activeSessions = await _dbContext.UserSessions
                .Where(session =>
                    session.UserId == user.Id &&
                    session.RevokedAtUtc == null &&
                    session.ExpiresAtUtc > now)
                .ToListAsync(cancellationToken);

            foreach (var session in activeSessions)
            {
                session.RevokedAtUtc = now;
                session.RevokedByUserId = actorUserId;
                session.RevocationReason =
                    "Sesion revocada por cambio de rol o estado administrativo.";
            }

            revokedSessions = activeSessions.Count;
            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogWarning(
                "SECURITY_ALERT AdministrativeAccessChanged ActorUserId={ActorUserId} UserId={UserId} RolesAdded={RolesAdded} RolesRemoved={RolesRemoved} RevokedSessions={RevokedSessions}.",
                actorUserId,
                user.Id,
                string.Join(",", rolesToAdd),
                string.Join(",", rolesToRemove),
                revokedSessions);
        }

        await _auditLogService.LogAsync(
            actorUserId,
            "UpdateUser",
            "Security",
            "Users",
            user.Id.ToString(),
            oldValues,
            new
            {
                user.Email,
                user.IsActive,
                user.EmailConfirmed,
                user.Person.FirstName,
                user.Person.LastName1,
                user.Person.LastName2,
                user.Person.Identification,
                Roles = requestedRoleNames.OrderBy(role => role).ToArray(),
                RevokedSessions = revokedSessions
            },
            clientContext,
            cancellationToken);

        return await BuildAdminUserDetailAsync(user, cancellationToken);
    }

    public async Task DeleteUserAsync(
        Guid userId,
        Guid actorUserId,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default)
    {
        if (actorUserId == userId)
        {
            throw new InvalidOperationException(
                "No puedes eliminar tu propio usuario.");
        }

        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(cancellationToken);
        var user = await _dbContext.Users
            .IgnoreQueryFilters()
            .Include(currentUser => currentUser.Person)
            .SingleOrDefaultAsync(
                currentUser => currentUser.Id == userId,
                cancellationToken)
            ?? throw new KeyNotFoundException(
                "No se encontro el usuario solicitado.");

        if (user.Person.IsDeleted)
        {
            throw new InvalidOperationException(
                "El usuario ya fue eliminado.");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);

        if (currentRoles.Contains(
                SystemRoles.SuperAdmin,
                StringComparer.OrdinalIgnoreCase) &&
            await CountOtherSuperAdminsAsync(userId, cancellationToken) == 0)
        {
            throw new InvalidOperationException(
                "Debe existir al menos un superadministrador activo.");
        }

        var oldValues = new
        {
            user.Email,
            user.IsActive,
            user.EmailConfirmed,
            user.Person.FirstName,
            user.Person.LastName1,
            user.Person.Identification,
            Roles = currentRoles.OrderBy(role => role).ToArray()
        };
        var now = DateTimeOffset.UtcNow;
        var activeSessions = await _dbContext.UserSessions
            .Where(session =>
                session.UserId == userId &&
                session.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var session in activeSessions)
        {
            session.RevokedAtUtc = now;
            session.RevocationReason = "Usuario eliminado por administracion.";
        }

        if (currentRoles.Count > 0)
        {
            EnsureIdentitySuccess(
                await _userManager.RemoveFromRolesAsync(user, currentRoles),
                "retirar los roles del usuario eliminado");
        }

        user.IsActive = false;
        user.UpdatedAtUtc = now;
        user.Person.IsActive = false;
        user.Person.IsDeleted = true;
        user.Person.DeletedAtUtc = now;
        user.Person.DeletedByUserId = actorUserId;
        user.Person.UpdatedAtUtc = now;
        user.Person.UpdatedByUserId = actorUserId;

        EnsureIdentitySuccess(
            await _userManager.UpdateAsync(user),
            "eliminar el usuario");
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(
            actorUserId,
            "DeleteUser",
            "Security",
            "Users",
            user.Id.ToString(),
            oldValues,
            new
            {
                user.Email,
                IsActive = false,
                IsDeleted = true,
                RevokedSessions = activeSessions.Count,
                Roles = Array.Empty<string>()
            },
            clientContext,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<AdminRoleResponse>> GetRolesAsync(
        CancellationToken cancellationToken = default)
    {
        var rolePermissions = await BuildRolePermissionLookupAsync(
            cancellationToken);
        var roleUserCounts = await BuildRoleUserCountLookupAsync(
            cancellationToken);
        var roles = await _roleManager.Roles
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return roles
            .OrderByDescending(role => SystemRoles.All.ContainsKey(
                role.Name ?? string.Empty))
            .ThenBy(role => role.Name)
            .Select(role => new AdminRoleResponse(
                role.Id,
                role.Name ?? string.Empty,
                role.Description,
                role.IsActive,
                SystemRoles.All.ContainsKey(role.Name ?? string.Empty),
                role.CreatedAtUtc,
                rolePermissions.GetValueOrDefault(role.Id) ?? [],
                roleUserCounts.GetValueOrDefault(role.Id)))
            .ToArray();
    }

    public async Task<AdminRoleResponse?> GetRoleAsync(
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        var role = await _roleManager.Roles
            .AsNoTracking()
            .SingleOrDefaultAsync(
                currentRole => currentRole.Id == roleId,
                cancellationToken);

        if (role is null)
        {
            return null;
        }

        var rolePermissions = await BuildRolePermissionLookupAsync(
            cancellationToken);
        var roleUserCounts = await BuildRoleUserCountLookupAsync(
            cancellationToken);

        return new AdminRoleResponse(
            role.Id,
            role.Name ?? string.Empty,
            role.Description,
            role.IsActive,
            SystemRoles.All.ContainsKey(role.Name ?? string.Empty),
            role.CreatedAtUtc,
            rolePermissions.GetValueOrDefault(role.Id) ?? [],
            roleUserCounts.GetValueOrDefault(role.Id));
    }

    public async Task<AdminRoleResponse> CreateRoleAsync(
        CreateRoleRequest request,
        Guid actorUserId,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default)
    {
        var roleName = NormalizeRoleName(request.Name);

        if (SystemRoles.All.ContainsKey(roleName))
        {
            throw new InvalidOperationException(
                "Ese nombre de rol esta reservado por el sistema.");
        }

        if (await _roleManager.FindByNameAsync(roleName) is not null)
        {
            throw new InvalidOperationException(
                "Ya existe un rol con ese nombre.");
        }

        var permissions = await ResolvePermissionsAsync(
            request.PermissionCodes,
            cancellationToken);

        var role = new ApplicationRole
        {
            Id = Guid.NewGuid(),
            Name = roleName,
            Description = NormalizeOptional(request.Description),
            IsActive = request.IsActive,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        EnsureIdentitySuccess(
            await _roleManager.CreateAsync(role),
            "crear el rol");

        if (permissions.Count > 0)
        {
            _dbContext.RolePermissions.AddRange(
                permissions.Select(permission => new RolePermission
                {
                    RoleId = role.Id,
                    PermissionId = permission.PermissionId,
                    AssignedAtUtc = DateTimeOffset.UtcNow,
                    AssignedByUserId = actorUserId
                }));

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        await _auditLogService.LogAsync(
            actorUserId,
            "CreateRole",
            "Security",
            "Roles",
            role.Id.ToString(),
            null,
            new
            {
                role.Name,
                role.Description,
                role.IsActive,
                PermissionCodes = permissions
                    .Select(permission => permission.Code)
                    .OrderBy(code => code)
                    .ToArray()
            },
            clientContext,
            cancellationToken);

        return await GetRoleAsync(role.Id, cancellationToken)
            ?? throw new InvalidOperationException(
                "No fue posible recargar el rol creado.");
    }

    public async Task<AdminRoleResponse> UpdateRoleAsync(
        Guid roleId,
        UpdateRoleRequest request,
        Guid actorUserId,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default)
    {
        var role = await _roleManager.Roles
            .SingleOrDefaultAsync(
                currentRole => currentRole.Id == roleId,
                cancellationToken)
            ?? throw new KeyNotFoundException(
                "No se encontro el rol solicitado.");

        if (SystemRoles.All.ContainsKey(role.Name ?? string.Empty))
        {
            throw new InvalidOperationException(
                "Los roles del sistema se sincronizan automaticamente y no se editan aqui.");
        }

        var permissions = await ResolvePermissionsAsync(
            request.PermissionCodes,
            cancellationToken);
        var existingPermissions = await _dbContext.RolePermissions
            .AsNoTracking()
            .Where(rolePermission => rolePermission.RoleId == roleId)
            .Join(
                _dbContext.Permissions.AsNoTracking(),
                rolePermission => rolePermission.PermissionId,
                permission => permission.PermissionId,
                (rolePermission, permission) => permission.Code)
            .OrderBy(code => code)
            .ToArrayAsync(cancellationToken);

        var oldValues = new
        {
            role.Name,
            role.Description,
            role.IsActive,
            PermissionCodes = existingPermissions
        };

        role.Description = NormalizeOptional(request.Description);
        role.IsActive = request.IsActive;

        EnsureIdentitySuccess(
            await _roleManager.UpdateAsync(role),
            "actualizar el rol");

        var currentAssignments = await _dbContext.RolePermissions
            .Where(rolePermission => rolePermission.RoleId == roleId)
            .ToListAsync(cancellationToken);

        _dbContext.RolePermissions.RemoveRange(currentAssignments);

        if (permissions.Count > 0)
        {
            _dbContext.RolePermissions.AddRange(
                permissions.Select(permission => new RolePermission
                {
                    RoleId = role.Id,
                    PermissionId = permission.PermissionId,
                    AssignedAtUtc = DateTimeOffset.UtcNow,
                    AssignedByUserId = actorUserId
                }));
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _auditLogService.LogAsync(
            actorUserId,
            "UpdateRole",
            "Security",
            "Roles",
            role.Id.ToString(),
            oldValues,
            new
            {
                role.Name,
                role.Description,
                role.IsActive,
                PermissionCodes = permissions
                    .Select(permission => permission.Code)
                    .OrderBy(code => code)
                    .ToArray()
            },
            clientContext,
            cancellationToken);

        return await GetRoleAsync(role.Id, cancellationToken)
            ?? throw new InvalidOperationException(
                "No fue posible recargar el rol actualizado.");
    }

    public async Task DeleteRoleAsync(
        Guid roleId,
        Guid actorUserId,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database
            .BeginTransactionAsync(cancellationToken);
        var role = await _roleManager.Roles
            .SingleOrDefaultAsync(
                currentRole => currentRole.Id == roleId,
                cancellationToken)
            ?? throw new KeyNotFoundException(
                "No se encontro el rol solicitado.");

        if (SystemRoles.All.ContainsKey(role.Name ?? string.Empty))
        {
            throw new InvalidOperationException(
                "Los roles base no se eliminan. Duplica el rol para personalizarlo.");
        }

        var assignedUserCount = await _dbContext
            .Set<IdentityUserRole<Guid>>()
            .CountAsync(
                userRole => userRole.RoleId == roleId,
                cancellationToken);

        if (assignedUserCount > 0)
        {
            throw new InvalidOperationException(
                $"El rol esta asignado a {assignedUserCount} usuario(s). " +
                "Retira esas asignaciones antes de eliminarlo.");
        }

        var permissionCodes = await _dbContext.RolePermissions
            .Where(rolePermission => rolePermission.RoleId == roleId)
            .Join(
                _dbContext.Permissions,
                rolePermission => rolePermission.PermissionId,
                permission => permission.PermissionId,
                (rolePermission, permission) => permission.Code)
            .OrderBy(code => code)
            .ToArrayAsync(cancellationToken);
        var rolePermissions = await _dbContext.RolePermissions
            .Where(rolePermission => rolePermission.RoleId == roleId)
            .ToListAsync(cancellationToken);

        _dbContext.RolePermissions.RemoveRange(rolePermissions);
        await _dbContext.SaveChangesAsync(cancellationToken);
        EnsureIdentitySuccess(
            await _roleManager.DeleteAsync(role),
            "eliminar el rol");

        await _auditLogService.LogAsync(
            actorUserId,
            "DeleteRole",
            "Security",
            "Roles",
            role.Id.ToString(),
            new
            {
                role.Name,
                role.Description,
                role.IsActive,
                PermissionCodes = permissionCodes
            },
            null,
            clientContext,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<PermissionGroupResponse>>
        GetPermissionCatalogAsync(
            CancellationToken cancellationToken = default)
    {
        var permissions = await _dbContext.Permissions
            .AsNoTracking()
            .Where(permission =>
                permission.IsActive &&
                !permission.IsDeleted)
            .OrderBy(permission => permission.Module)
            .ThenBy(permission => permission.Name)
            .ToListAsync(cancellationToken);

        return permissions
            .GroupBy(permission => permission.Module, StringComparer.Ordinal)
            .Select(group => new PermissionGroupResponse(
                group.Key,
                group.Select(permission => new PermissionResponse(
                        permission.PermissionId,
                        permission.Code,
                        permission.Module,
                        permission.Name,
                        permission.Description,
                        permission.IsActive))
                    .ToArray()))
            .OrderBy(group => group.Module)
            .ToArray();
    }

    public async Task<IReadOnlyCollection<AuditEntryResponse>>
        GetRecentAuditEntriesAsync(
            int take,
            CancellationToken cancellationToken = default)
    {
        var clampedTake = Math.Clamp(take, 1, 200);
        var result = await LoadAuditStreamAsync(
            new AuditSearchRequest(),
            0,
            clampedTake,
            cancellationToken);

        return result.Entries;
    }

    public async Task<AuditPageResponse> SearchAuditEntriesAsync(
        AuditSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        var pageSize = Math.Clamp(request.PageSize, 10, 100);
        var requestedPage = Math.Max(1, request.Page);
        var result = await LoadAuditStreamAsync(
            request,
            (requestedPage - 1) * pageSize,
            pageSize,
            cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(
            result.TotalCount / (double)pageSize));
        var page = Math.Clamp(requestedPage, 1, totalPages);

        if (page != requestedPage)
        {
            result = await LoadAuditStreamAsync(
                request,
                (page - 1) * pageSize,
                pageSize,
                cancellationToken);
        }

        return new AuditPageResponse(
            result.Entries,
            result.TotalCount,
            page,
            pageSize,
            totalPages);
    }

    public async Task<AuditExportResponse> ExportAuditEntriesAsync(
        AuditSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await LoadAuditStreamAsync(
            request,
            0,
            AuditExportLimit,
            cancellationToken);
        var csv = new StringBuilder();
        AppendCsvRow(
            csv,
            "Fecha UTC",
            "Origen",
            "Accion",
            "Resultado",
            "Usuario",
            "Entidad",
            "Registro",
            "IP",
            "Riesgo",
            "Correlacion",
            "Valores anteriores",
            "Valores nuevos");

        foreach (var entry in result.Entries)
        {
            AppendCsvRow(
                csv,
                entry.OccurredAtUtc.ToString("O", CultureInfo.InvariantCulture),
                entry.Source,
                entry.Action,
                entry.WasSuccessful switch
                {
                    true => "Exitoso",
                    false => "Fallido",
                    _ => string.Empty
                },
                entry.UserEmail ?? string.Empty,
                entry.TableName,
                entry.RecordId ?? string.Empty,
                entry.IpAddressMasked ?? string.Empty,
                entry.RiskScore?.ToString(CultureInfo.InvariantCulture) ??
                    string.Empty,
                entry.CorrelationId.ToString(),
                entry.OldValuesJson ?? string.Empty,
                entry.NewValuesJson ?? string.Empty);
        }

        var body = Encoding.UTF8.GetBytes(csv.ToString());
        var preamble = Encoding.UTF8.GetPreamble();
        var content = new byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, content, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, content, preamble.Length, body.Length);

        return new AuditExportResponse(
            content,
            $"auditoria-isc-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss}.csv");
    }

    private async Task<AuditStreamResult> LoadAuditStreamAsync(
        AuditSearchRequest request,
        int skip,
        int take,
        CancellationToken cancellationToken)
    {
        var source = request.Source.Trim().ToLowerInvariant();
        var includeAdministration = source is "all" or "administration";
        var includeAuthentication = source is "all" or "authentication";
        var search = NormalizeOptional(request.Search);
        var action = NormalizeOptional(request.Action);
        var recordId = NormalizeOptional(request.RecordId);
        var dateFrom = request.DateFrom.HasValue
            ? new DateTimeOffset(
                request.DateFrom.Value.ToDateTime(
                    TimeOnly.MinValue,
                    DateTimeKind.Utc))
            : (DateTimeOffset?)null;
        var dateToExclusive = request.DateTo.HasValue
            ? new DateTimeOffset(
                request.DateTo.Value.AddDays(1).ToDateTime(
                    TimeOnly.MinValue,
                    DateTimeKind.Utc))
            : (DateTimeOffset?)null;

        var administrativeQuery = _dbContext.AuditLogs
            .AsNoTracking()
            .GroupJoin(
                _dbContext.Users.AsNoTracking().IgnoreQueryFilters(),
                entry => entry.UserId,
                user => user.Id,
                (entry, users) => new { entry, users })
            .SelectMany(
                pair => pair.users.DefaultIfEmpty(),
                (pair, user) => new { pair.entry, user });
        var authenticationQuery = _dbContext.AuthenticationEvents
            .AsNoTracking()
            .GroupJoin(
                _dbContext.Users.AsNoTracking().IgnoreQueryFilters(),
                entry => entry.UserId,
                user => user.Id,
                (entry, users) => new { entry, users })
            .SelectMany(
                pair => pair.users.DefaultIfEmpty(),
                (pair, user) => new { pair.entry, user });

        if (search is not null)
        {
            var pattern = $"%{search}%";
            var matchingAuthenticationTypes = Enum
                .GetValues<AuthenticationEventType>()
                .Where(eventType => eventType.ToString().Contains(
                    search,
                    StringComparison.OrdinalIgnoreCase))
                .ToArray();
            var hasCorrelation = Guid.TryParse(search, out var correlationId);

            administrativeQuery = administrativeQuery.Where(item =>
                EF.Functions.Like(item.entry.Action, pattern) ||
                EF.Functions.Like(item.entry.TableName, pattern) ||
                EF.Functions.Like(
                    item.entry.RecordId ?? string.Empty,
                    pattern) ||
                (item.user != null &&
                 EF.Functions.Like(item.user.Email ?? string.Empty, pattern)) ||
                (hasCorrelation && item.entry.CorrelationId == correlationId));
            authenticationQuery = authenticationQuery.Where(item =>
                matchingAuthenticationTypes.Contains(item.entry.EventType) ||
                EF.Functions.Like(
                    item.entry.FailureReason ?? string.Empty,
                    pattern) ||
                (item.user != null &&
                 EF.Functions.Like(item.user.Email ?? string.Empty, pattern)) ||
                (hasCorrelation && item.entry.CorrelationId == correlationId));
        }

        if (action is not null)
        {
            administrativeQuery = administrativeQuery.Where(item =>
                item.entry.Action == action);
            authenticationQuery = Enum.TryParse<AuthenticationEventType>(
                action,
                true,
                out var eventType)
                ? authenticationQuery.Where(item =>
                    item.entry.EventType == eventType)
                : authenticationQuery.Where(_ => false);
        }

        if (recordId is not null)
        {
            administrativeQuery = administrativeQuery.Where(item =>
                item.entry.RecordId == recordId);
            authenticationQuery = Guid.TryParse(recordId, out var userId)
                ? authenticationQuery.Where(item => item.entry.UserId == userId)
                : authenticationQuery.Where(_ => false);
        }

        if (dateFrom.HasValue)
        {
            administrativeQuery = administrativeQuery.Where(item =>
                item.entry.OccurredAtUtc >= dateFrom.Value);
            authenticationQuery = authenticationQuery.Where(item =>
                item.entry.OccurredAtUtc >= dateFrom.Value);
        }

        if (dateToExclusive.HasValue)
        {
            administrativeQuery = administrativeQuery.Where(item =>
                item.entry.OccurredAtUtc < dateToExclusive.Value);
            authenticationQuery = authenticationQuery.Where(item =>
                item.entry.OccurredAtUtc < dateToExclusive.Value);
        }

        var administrativeCount = includeAdministration
            ? await administrativeQuery.CountAsync(cancellationToken)
            : 0;
        var authenticationCount = includeAuthentication
            ? await authenticationQuery.CountAsync(cancellationToken)
            : 0;
        var sourceTake = Math.Max(1, skip + take);
        var entries = new List<AuditEntryResponse>(
            Math.Min(sourceTake * 2, administrativeCount + authenticationCount));

        if (includeAdministration)
        {
            var rows = await administrativeQuery
                .OrderByDescending(item => item.entry.OccurredAtUtc)
                .Take(sourceTake)
                .Select(item => new
                {
                    item.entry.AuditLogId,
                    item.entry.Action,
                    item.entry.SchemaName,
                    item.entry.TableName,
                    item.entry.RecordId,
                    UserEmail = item.user != null ? item.user.Email : null,
                    item.entry.IpAddressMasked,
                    item.entry.CorrelationId,
                    item.entry.OccurredAtUtc,
                    item.entry.OldValuesJson,
                    item.entry.NewValuesJson
                })
                .ToArrayAsync(cancellationToken);

            entries.AddRange(rows.Select(row => new AuditEntryResponse(
                row.AuditLogId,
                $"administration:{row.AuditLogId}",
                "administration",
                row.Action,
                row.SchemaName,
                row.TableName,
                row.RecordId,
                row.UserEmail,
                row.IpAddressMasked,
                row.CorrelationId,
                row.OccurredAtUtc,
                row.OldValuesJson,
                row.NewValuesJson,
                null,
                null)));
        }

        if (includeAuthentication)
        {
            var rows = await authenticationQuery
                .OrderByDescending(item => item.entry.OccurredAtUtc)
                .Take(sourceTake)
                .Select(item => new
                {
                    item.entry.AuthenticationEventId,
                    item.entry.UserId,
                    item.entry.EventType,
                    item.entry.WasSuccessful,
                    item.entry.FailureReason,
                    UserEmail = item.user != null ? item.user.Email : null,
                    item.entry.IpAddressMasked,
                    item.entry.RiskScore,
                    item.entry.CorrelationId,
                    item.entry.OccurredAtUtc
                })
                .ToArrayAsync(cancellationToken);

            entries.AddRange(rows.Select(row => new AuditEntryResponse(
                -row.AuthenticationEventId,
                $"authentication:{row.AuthenticationEventId}",
                "authentication",
                row.EventType.ToString(),
                "Security",
                "AuthenticationEvents",
                row.UserId?.ToString(),
                row.UserEmail,
                row.IpAddressMasked,
                row.CorrelationId,
                row.OccurredAtUtc,
                null,
                JsonSerializer.Serialize(
                    new
                    {
                        row.WasSuccessful,
                        row.FailureReason,
                        row.RiskScore
                    },
                    AuditSerializerOptions),
                row.WasSuccessful,
                row.RiskScore)));
        }

        return new AuditStreamResult(
            entries
                .OrderByDescending(entry => entry.OccurredAtUtc)
                .Skip(skip)
                .Take(take)
                .ToArray(),
            administrativeCount + authenticationCount);
    }

    private static void AppendCsvRow(
        StringBuilder builder,
        params string[] values)
    {
        builder.AppendLine(string.Join(",", values.Select(CsvEscape)));
    }

    private static string CsvEscape(string value)
    {
        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    private sealed record AuditStreamResult(
        IReadOnlyCollection<AuditEntryResponse> Entries,
        int TotalCount);

    private async Task<Dictionary<Guid, string[]>> BuildRoleLookupAsync(
        CancellationToken cancellationToken)
    {
        return await _dbContext.Set<IdentityUserRole<Guid>>()
            .AsNoTracking()
            .Join(
                _dbContext.Roles.AsNoTracking(),
                userRole => userRole.RoleId,
                role => role.Id,
                (userRole, role) => new
                {
                    userRole.UserId,
                    RoleName = role.Name
                })
            .Where(item => item.RoleName != null)
            .GroupBy(item => item.UserId)
            .ToDictionaryAsync(
                group => group.Key,
                group => group
                    .Select(item => item.RoleName!)
                    .OrderBy(role => role)
                    .ToArray(),
                cancellationToken);
    }

    private async Task<Dictionary<Guid, string[]>> BuildRolePermissionLookupAsync(
        CancellationToken cancellationToken)
    {
        return await _dbContext.RolePermissions
            .AsNoTracking()
            .Join(
                _dbContext.Permissions.AsNoTracking(),
                rolePermission => rolePermission.PermissionId,
                permission => permission.PermissionId,
                (rolePermission, permission) => new
                {
                    rolePermission.RoleId,
                    permission.Code
                })
            .GroupBy(item => item.RoleId)
            .ToDictionaryAsync(
                group => group.Key,
                group => group
                    .Select(item => item.Code)
                    .OrderBy(code => code)
                    .ToArray(),
                cancellationToken);
    }

    private async Task<Dictionary<Guid, int>> BuildRoleUserCountLookupAsync(
        CancellationToken cancellationToken)
    {
        return await _dbContext.Set<IdentityUserRole<Guid>>()
            .AsNoTracking()
            .GroupBy(userRole => userRole.RoleId)
            .ToDictionaryAsync(
                group => group.Key,
                group => group.Count(),
                cancellationToken);
    }

    private async Task<Dictionary<Guid, int>> BuildSessionCountLookupAsync(
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        return await _dbContext.UserSessions
            .AsNoTracking()
            .Where(session =>
                session.RevokedAtUtc == null &&
                session.ExpiresAtUtc > now)
            .GroupBy(session => session.UserId)
            .ToDictionaryAsync(
                group => group.Key,
                group => group.Count(),
                cancellationToken);
    }

    private async Task<AdminUserDetailResponse> BuildAdminUserDetailAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var activeSessionCount = await _dbContext.UserSessions
            .AsNoTracking()
            .CountAsync(
                session =>
                    session.UserId == user.Id &&
                    session.RevokedAtUtc == null &&
                    session.ExpiresAtUtc > DateTimeOffset.UtcNow,
                cancellationToken);

        return new AdminUserDetailResponse(
            user.Id,
            user.PersonId,
            user.Email ?? string.Empty,
            BuildFullName(user.Person),
            user.Person.FirstName,
            user.Person.LastName1,
            user.Person.LastName2,
            user.Person.Identification,
            user.Person.BirthDate,
            user.Person.Phone,
            user.Person.Nationality,
            user.Person.Address,
            user.IsActive && user.Person.IsActive && !user.Person.IsDeleted,
            user.Person.IsDeleted,
            user.EmailConfirmed,
            user.CreatedAtUtc,
            user.UpdatedAtUtc,
            user.LastLoginAtUtc,
            activeSessionCount,
            roles.OrderBy(role => role).ToArray());
    }

    private async Task<List<ApplicationRole>> ResolveRolesAsync(
        IEnumerable<string> roleNames,
        CancellationToken cancellationToken)
    {
        var normalizedNames = roleNames
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Select(role => role.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (normalizedNames.Length == 0)
        {
            throw new InvalidOperationException(
                "Debes seleccionar al menos un rol.");
        }

        var roles = await _roleManager.Roles
            .Where(role =>
                role.Name != null &&
                normalizedNames.Contains(role.Name))
            .ToListAsync(cancellationToken);

        if (roles.Count != normalizedNames.Length)
        {
            var foundNames = roles
                .Select(role => role.Name!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var missing = normalizedNames
                .Where(roleName => !foundNames.Contains(roleName))
                .ToArray();

            throw new InvalidOperationException(
                "No se encontraron los roles: " +
                string.Join(", ", missing));
        }

        var inactiveRoles = roles
            .Where(role => !role.IsActive)
            .Select(role => role.Name!)
            .ToArray();

        if (inactiveRoles.Length > 0)
        {
            throw new InvalidOperationException(
                "No se pueden asignar roles inactivos: " +
                string.Join(", ", inactiveRoles));
        }

        return roles;
    }

    private async Task<List<Permission>> ResolvePermissionsAsync(
        IEnumerable<string> permissionCodes,
        CancellationToken cancellationToken)
    {
        var normalizedCodes = permissionCodes
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Select(code => code.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (normalizedCodes.Length == 0)
        {
            return [];
        }

        var permissions = await _dbContext.Permissions
            .IgnoreQueryFilters()
            .Where(permission =>
                normalizedCodes.Contains(permission.Code))
            .ToListAsync(cancellationToken);

        if (permissions.Count != normalizedCodes.Length)
        {
            var foundCodes = permissions
                .Select(permission => permission.Code)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var missing = normalizedCodes
                .Where(code => !foundCodes.Contains(code))
                .ToArray();

            throw new InvalidOperationException(
                "No se encontraron los permisos: " +
                string.Join(", ", missing));
        }

        var inactivePermissions = permissions
            .Where(permission =>
                !permission.IsActive ||
                permission.IsDeleted)
            .Select(permission => permission.Code)
            .ToArray();

        if (inactivePermissions.Length > 0)
        {
            throw new InvalidOperationException(
                "No se pueden usar permisos inactivos: " +
                string.Join(", ", inactivePermissions));
        }

        return permissions;
    }

    private async Task EnsureEmailAvailableAsync(
        string normalizedEmail,
        Guid? currentUserId,
        CancellationToken cancellationToken)
    {
        var exists = await _dbContext.Users
            .IgnoreQueryFilters()
            .AnyAsync(
                user =>
                    user.NormalizedEmail == normalizedEmail &&
                    (!currentUserId.HasValue || user.Id != currentUserId.Value),
                cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException(
                "Ya existe una cuenta registrada con ese correo.");
        }
    }

    private async Task EnsureIdentificationAvailableAsync(
        string identificationNormalized,
        Guid? currentPersonId,
        CancellationToken cancellationToken)
    {
        var exists = await _dbContext.People
            .IgnoreQueryFilters()
            .AnyAsync(
                person =>
                    person.IdentificationNormalized ==
                        identificationNormalized &&
                    !person.IsDeleted &&
                    (!currentPersonId.HasValue ||
                     person.PersonId != currentPersonId.Value),
                cancellationToken);

        if (exists)
        {
            throw new InvalidOperationException(
                "La identificacion ya esta registrada.");
        }
    }

    private async Task<int> CountOtherSuperAdminsAsync(
        Guid excludedUserId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Set<IdentityUserRole<Guid>>()
            .AsNoTracking()
            .Join(
                _dbContext.Roles.AsNoTracking(),
                userRole => userRole.RoleId,
                role => role.Id,
                (userRole, role) => new
                {
                    userRole.UserId,
                    RoleName = role.Name
                })
            .Join(
                _dbContext.Users
                    .AsNoTracking()
                    .IgnoreQueryFilters()
                    .Include(user => user.Person),
                item => item.UserId,
                user => user.Id,
                (item, user) => new { item.RoleName, User = user })
            .CountAsync(
                item =>
                    item.User.Id != excludedUserId &&
                    string.Equals(
                        item.RoleName,
                        SystemRoles.SuperAdmin,
                        StringComparison.OrdinalIgnoreCase) &&
                    item.User.IsActive &&
                    item.User.Person.IsActive &&
                    !item.User.Person.IsDeleted,
                cancellationToken);
    }

    private string BuildEmailConfirmationUrl(Guid userId, string code)
    {
        var baseUrl = _localRegistrationOptions.PublicBaseUrl?.Trim();

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            var httpContext = _httpContextAccessor.HttpContext
                ?? throw new InvalidOperationException(
                    "No fue posible resolver la URL publica para la verificacion.");

            baseUrl =
                $"{httpContext.Request.Scheme}://" +
                $"{httpContext.Request.Host}" +
                $"{httpContext.Request.PathBase}";
        }

        var baseUri = new Uri(
            baseUrl.EndsWith("/", StringComparison.Ordinal)
                ? baseUrl
                : $"{baseUrl}/",
            UriKind.Absolute);
        var confirmationUri = new Uri(
            baseUri,
            _localRegistrationOptions.ConfirmationPath);

        return QueryHelpers.AddQueryString(
            confirmationUri.ToString(),
            new Dictionary<string, string?>
            {
                ["userId"] = userId.ToString(),
                ["code"] = EncodeToken(code)
            });
    }

    private static string BuildFullName(Person person)
    {
        return string.Join(
            " ",
            new[]
            {
                person.FirstName,
                person.LastName1,
                person.LastName2
            }.Where(value => !string.IsNullOrWhiteSpace(value)));
    }

    private static string NormalizeRequired(string value)
    {
        return value.Trim();
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static string NormalizeIdentification(string value)
    {
        return value
            .Trim()
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .ToUpperInvariant();
    }

    private static string NormalizeRoleName(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();
        var builder = new StringBuilder(normalized.Length);
        var separatorPending = false;

        foreach (var character in normalized)
        {
            if (char.IsLetterOrDigit(character))
            {
                if (separatorPending && builder.Length > 0)
                {
                    builder.Append('_');
                }

                builder.Append(character);
                separatorPending = false;
            }
            else
            {
                separatorPending = true;
            }
        }

        var roleName = builder.ToString().Trim('_');

        return string.IsNullOrWhiteSpace(roleName)
            ? throw new InvalidOperationException(
                "El nombre del rol no es valido.")
            : roleName;
    }

    private static string EncodeToken(string code)
    {
        return WebEncoders.Base64UrlEncode(
            Encoding.UTF8.GetBytes(code));
    }

    private static void EnsureIdentitySuccess(
        IdentityResult result,
        string operation)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join(
            "; ",
            result.Errors.Select(error =>
                $"{error.Code}: {error.Description}"));

        throw new InvalidOperationException(
            $"No fue posible {operation}. {errors}");
    }
}
