using InterSanCarlos.Domain.Entities.People;
using InterSanCarlos.Domain.Entities.Security;
using InterSanCarlos.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InterSanCarlos.Infrastructure.Persistence.Seed;

public sealed class InitialDataSeeder
{
    private readonly InterSanCarlosDbContext _dbContext;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly InitialAdminOptions _adminOptions;
    private readonly ILogger<InitialDataSeeder> _logger;

    public InitialDataSeeder(
        InterSanCarlosDbContext dbContext,
        RoleManager<ApplicationRole> roleManager,
        UserManager<ApplicationUser> userManager,
        IOptions<InitialAdminOptions> adminOptions,
        ILogger<InitialDataSeeder> logger)
    {
        _dbContext = dbContext;
        _roleManager = roleManager;
        _userManager = userManager;
        _adminOptions = adminOptions.Value;
        _logger = logger;
    }

    public async Task SeedAsync(
        CancellationToken cancellationToken = default)
    {
        ValidateCatalog();

        await SeedRolesAsync();
        await SeedPermissionsAsync(cancellationToken);
        await SeedRolePermissionsAsync(cancellationToken);
        await SeedInitialAdministratorAsync(cancellationToken);

        _logger.LogInformation(
            "La inicializacion de roles y permisos finalizo correctamente.");
    }

    private async Task SeedRolesAsync()
    {
        foreach (var roleDefinition in SystemRoles.All)
        {
            var roleName = roleDefinition.Key;
            var description = roleDefinition.Value;

            var role = await _roleManager.FindByNameAsync(roleName);

            if (role is null)
            {
                role = new ApplicationRole
                {
                    Id = Guid.NewGuid(),
                    Name = roleName,
                    Description = description,
                    IsActive = true,
                    CreatedAtUtc = DateTimeOffset.UtcNow
                };

                EnsureIdentitySuccess(
                    await _roleManager.CreateAsync(role),
                    $"crear el rol '{roleName}'");

                continue;
            }

            var requiresUpdate =
                role.Description != description ||
                !role.IsActive;

            if (!requiresUpdate)
            {
                continue;
            }

            role.Description = description;
            role.IsActive = true;

            EnsureIdentitySuccess(
                await _roleManager.UpdateAsync(role),
                $"actualizar el rol '{roleName}'");
        }
    }

    private async Task SeedPermissionsAsync(
        CancellationToken cancellationToken)
    {
        var existingPermissions = await _dbContext.Permissions
            .IgnoreQueryFilters()
            .ToListAsync(cancellationToken);

        var permissionByCode = existingPermissions.ToDictionary(
            permission => permission.Code,
            StringComparer.OrdinalIgnoreCase);

        foreach (var definition in SystemPermissions.All)
        {
            if (!permissionByCode.TryGetValue(
                    definition.Code,
                    out var permission))
            {
                permission = new Permission
                {
                    PermissionId = Guid.NewGuid(),
                    Code = definition.Code,
                    Module = definition.Module,
                    Name = definition.Name,
                    Description = definition.Description,
                    IsActive = true,
                    IsDeleted = false,
                    CreatedAtUtc = DateTimeOffset.UtcNow
                };

                _dbContext.Permissions.Add(permission);
                permissionByCode[permission.Code] = permission;

                continue;
            }

            var hasChanges =
                !string.Equals(
                    permission.Module,
                    definition.Module,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    permission.Name,
                    definition.Name,
                    StringComparison.Ordinal) ||
                !string.Equals(
                    permission.Description,
                    definition.Description,
                    StringComparison.Ordinal) ||
                !permission.IsActive ||
                permission.IsDeleted;

            if (!hasChanges)
            {
                continue;
            }

            permission.Module = definition.Module;
            permission.Name = definition.Name;
            permission.Description = definition.Description;
            permission.IsActive = true;
            permission.IsDeleted = false;
            permission.DeletedAtUtc = null;
            permission.DeletedByUserId = null;
            permission.UpdatedAtUtc = DateTimeOffset.UtcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedRolePermissionsAsync(
        CancellationToken cancellationToken)
    {
        var roles = await _roleManager.Roles
            .Where(role => role.Name != null)
            .ToListAsync(cancellationToken);

        var rolesByName = roles.ToDictionary(
            role => role.Name!,
            StringComparer.OrdinalIgnoreCase);

        var permissions = await _dbContext.Permissions
            .AsNoTracking()
            .Where(permission =>
                permission.IsActive &&
                !permission.IsDeleted)
            .ToListAsync(cancellationToken);

        var permissionsByCode = permissions.ToDictionary(
            permission => permission.Code,
            StringComparer.OrdinalIgnoreCase);

        var desiredAssignments = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var roleAssignment in RolePermissionMatrix.Assignments)
        {
            if (!rolesByName.TryGetValue(
                    roleAssignment.Key,
                    out var role))
            {
                throw new InvalidOperationException(
                    $"No se encontro el rol '{roleAssignment.Key}'.");
            }

            foreach (var permissionCode in roleAssignment.Value.Distinct(
                         StringComparer.OrdinalIgnoreCase))
            {
                if (!permissionsByCode.TryGetValue(
                        permissionCode,
                        out var permission))
                {
                    throw new InvalidOperationException(
                        $"No se encontro el permiso '{permissionCode}'.");
                }

                desiredAssignments.Add(
                    GetAssignmentKey(
                        role.Id,
                        permission.PermissionId));
            }
        }

        var existingAssignments = await _dbContext.RolePermissions
            .ToListAsync(cancellationToken);

        var systemRoleIds = RolePermissionMatrix.Assignments.Keys
            .Select(roleName => rolesByName[roleName].Id)
            .ToHashSet();

        var obsoleteAssignments = existingAssignments
            .Where(assignment =>
                systemRoleIds.Contains(assignment.RoleId) &&
                !desiredAssignments.Contains(
                    GetAssignmentKey(
                        assignment.RoleId,
                        assignment.PermissionId)))
            .ToList();

        if (obsoleteAssignments.Count > 0)
        {
            _dbContext.RolePermissions.RemoveRange(obsoleteAssignments);
        }

        var obsoleteKeys = obsoleteAssignments
            .Select(assignment =>
                GetAssignmentKey(
                    assignment.RoleId,
                    assignment.PermissionId))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var existingKeys = existingAssignments
            .Select(assignment =>
                GetAssignmentKey(
                    assignment.RoleId,
                    assignment.PermissionId))
            .Where(key => !obsoleteKeys.Contains(key))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var roleAssignment in RolePermissionMatrix.Assignments)
        {
            if (!rolesByName.TryGetValue(
                    roleAssignment.Key,
                    out var role))
            {
                throw new InvalidOperationException(
                    $"No se encontro el rol '{roleAssignment.Key}'.");
            }

            foreach (var permissionCode in roleAssignment.Value.Distinct(
                         StringComparer.OrdinalIgnoreCase))
            {
                if (!permissionsByCode.TryGetValue(
                        permissionCode,
                        out var permission))
                {
                    throw new InvalidOperationException(
                        $"No se encontro el permiso '{permissionCode}'.");
                }

                var assignmentKey = GetAssignmentKey(
                    role.Id,
                    permission.PermissionId);

                if (existingKeys.Contains(assignmentKey))
                {
                    continue;
                }

                _dbContext.RolePermissions.Add(new RolePermission
                {
                    RoleId = role.Id,
                    PermissionId = permission.PermissionId,
                    AssignedAtUtc = DateTimeOffset.UtcNow,
                    AssignedByUserId = null
                });

                existingKeys.Add(assignmentKey);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedInitialAdministratorAsync(
        CancellationToken cancellationToken)
    {
        var email = _adminOptions.Email?.Trim();
        var password = _adminOptions.Password;

        if (string.IsNullOrWhiteSpace(email))
        {
            _logger.LogWarning(
                "No se creo el superadministrador porque InitialAdmin:Email no esta configurado.");

            return;
        }

        var user = await _userManager.FindByEmailAsync(email);

        if (user is null)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new InvalidOperationException(
                    "InitialAdmin:Password es obligatorio para crear el primer administrador.");
            }

            var person = await _dbContext.People
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(
                    currentPerson => currentPerson.Email == email,
                    cancellationToken);

            if (person is null)
            {
                person = new Person
                {
                    PersonId = Guid.NewGuid(),
                    FirstName = _adminOptions.FirstName.Trim(),
                    LastName1 = _adminOptions.LastName1.Trim(),
                    LastName2 = NormalizeOptional(
                        _adminOptions.LastName2),
                    Email = email,
                    IsActive = true,
                    IsDeleted = false,
                    CreatedAtUtc = DateTimeOffset.UtcNow
                };

                _dbContext.People.Add(person);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            else
            {
                person.IsDeleted = false;
                person.IsActive = true;
                person.DeletedAtUtc = null;
                person.DeletedByUserId = null;

                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            user = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                PersonId = person.PersonId,
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                IsActive = true,
                LockoutEnabled = true,
                CreatedAtUtc = DateTimeOffset.UtcNow
            };

            EnsureIdentitySuccess(
                await _userManager.CreateAsync(user, password),
                "crear el usuario superadministrador");
        }
        else if (!user.IsActive)
        {
            _logger.LogWarning(
                "El superadministrador inicial existe, pero está desactivado. " +
                "El seeder no lo reactivará automáticamente.");

            return;
        }

        if (!await _userManager.IsInRoleAsync(
                user,
                SystemRoles.SuperAdmin))
        {
            EnsureIdentitySuccess(
                await _userManager.AddToRoleAsync(
                    user,
                    SystemRoles.SuperAdmin),
                "asignar el rol super_admin");
        }
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static string GetAssignmentKey(
        Guid roleId,
        Guid permissionId)
    {
        return $"{roleId:N}:{permissionId:N}";
    }

    private static void ValidateCatalog()
    {
        var duplicatedPermissions = SystemPermissions.All
            .GroupBy(
                permission => permission.Code,
                StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();

        if (duplicatedPermissions.Length > 0)
        {
            throw new InvalidOperationException(
                $"Hay permisos duplicados: {string.Join(", ", duplicatedPermissions)}");
        }

        var knownPermissions = SystemPermissions.All
            .Select(permission => permission.Code)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var unknownPermissions = RolePermissionMatrix.Assignments
            .SelectMany(assignment => assignment.Value)
            .Where(permission => !knownPermissions.Contains(permission))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (unknownPermissions.Length > 0)
        {
            throw new InvalidOperationException(
                "La matriz contiene permisos desconocidos: " +
                string.Join(", ", unknownPermissions));
        }

        var knownRoles = SystemRoles.All.Keys
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var unknownRoles = RolePermissionMatrix.Assignments.Keys
            .Where(role => !knownRoles.Contains(role))
            .ToArray();

        if (unknownRoles.Length > 0)
        {
            throw new InvalidOperationException(
                "La matriz contiene roles desconocidos: " +
                string.Join(", ", unknownRoles));
        }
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
