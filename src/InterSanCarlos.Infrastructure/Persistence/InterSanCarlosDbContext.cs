using InterSanCarlos.Domain.Entities.Audit;
using InterSanCarlos.Domain.Entities.Clubs;
using InterSanCarlos.Domain.Entities.Football;
using InterSanCarlos.Domain.Entities.People;
using InterSanCarlos.Domain.Entities.Security;
using InterSanCarlos.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace InterSanCarlos.Infrastructure.Persistence;

public sealed class InterSanCarlosDbContext
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    public InterSanCarlosDbContext(
        DbContextOptions<InterSanCarlosDbContext> options)
        : base(options)
    {
    }

    public DbSet<Person> People => Set<Person>();

    public DbSet<Club> Clubs => Set<Club>();

    public DbSet<Season> Seasons => Set<Season>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Team> Teams => Set<Team>();

    public DbSet<TeamSeason> TeamSeasons => Set<TeamSeason>();

    public DbSet<Competition> Competitions => Set<Competition>();

    public DbSet<Position> Positions => Set<Position>();

    public DbSet<Player> Players => Set<Player>();

    public DbSet<PlayerTeamMembership> PlayerTeamMemberships =>
        Set<PlayerTeamMembership>();

    public DbSet<GuardianPlayerLink> GuardianPlayerLinks =>
        Set<GuardianPlayerLink>();

    public DbSet<PlayerPrivacyConsent> PlayerPrivacyConsents =>
        Set<PlayerPrivacyConsent>();

    public DbSet<Permission> Permissions => Set<Permission>();

    public DbSet<RolePermission> RolePermissions =>
        Set<RolePermission>();

    public DbSet<UserClubScope> UserClubScopes =>
        Set<UserClubScope>();

    public DbSet<UserTeamScope> UserTeamScopes =>
        Set<UserTeamScope>();

    public DbSet<MfaChallenge> MfaChallenges =>
        Set<MfaChallenge>();

    public DbSet<UserSession> UserSessions =>
        Set<UserSession>();

    public DbSet<AuthenticationEvent> AuthenticationEvents =>
        Set<AuthenticationEvent>();

    public DbSet<AuditLog> AuditLogs =>
        Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        ConfigureIdentity(builder);
        ConfigurePeople(builder);

        builder.ApplyConfigurationsFromAssembly(
            typeof(InterSanCarlosDbContext).Assembly);
    }

    private static void ConfigureIdentity(ModelBuilder builder)
    {
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.ToTable("Users", "Security");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.IsActive)
                .HasDefaultValue(true);

            entity.Property(x => x.CreatedAtUtc)
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.PersonId)
                .IsUnique()
                .HasDatabaseName("UX_Users_PersonId");

            entity.HasIndex(x => x.NormalizedEmail)
                .IsUnique()
                .HasFilter("[NormalizedEmail] IS NOT NULL")
                .HasDatabaseName("UX_Users_NormalizedEmail");

            entity.HasOne(x => x.Person)
                .WithOne()
                .HasForeignKey<ApplicationUser>(x => x.PersonId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ApplicationRole>(entity =>
        {
            entity.ToTable("Roles", "Security");

            entity.Property(x => x.Description)
                .HasMaxLength(250);

            entity.Property(x => x.IsActive)
                .HasDefaultValue(true);

            entity.Property(x => x.CreatedAtUtc)
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();
        });

        builder.Entity<IdentityUserRole<Guid>>()
            .ToTable("UserRoles", "Security");

        builder.Entity<IdentityUserClaim<Guid>>()
            .ToTable("UserClaims", "Security");

        builder.Entity<IdentityUserLogin<Guid>>()
            .ToTable("UserLogins", "Security");

        builder.Entity<IdentityRoleClaim<Guid>>()
            .ToTable("RoleClaims", "Security");

        builder.Entity<IdentityUserToken<Guid>>()
            .ToTable("UserTokens", "Security");
    }

    private static void ConfigurePeople(ModelBuilder builder)
    {
        builder.Entity<Person>(entity =>
        {
            entity.ToTable("People", "Person");

            entity.HasKey(x => x.PersonId);

            entity.Property(x => x.PersonId)
                .HasDefaultValueSql("NEWSEQUENTIALID()");

            entity.Property(x => x.FirstName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.LastName1)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.LastName2)
                .HasMaxLength(100);

            entity.Property(x => x.Identification)
                .HasMaxLength(50);

            entity.Property(x => x.IdentificationNormalized)
                .HasMaxLength(50);

            entity.Property(x => x.Email)
                .HasMaxLength(256);

            entity.Property(x => x.Phone)
                .HasMaxLength(30);

            entity.Property(x => x.Nationality)
                .HasMaxLength(100);

            entity.Property(x => x.Address)
                .HasMaxLength(300);

            entity.Property(x => x.IsActive)
                .HasDefaultValue(true);

            entity.Property(x => x.IsDeleted)
                .HasDefaultValue(false);

            entity.Property(x => x.CreatedAtUtc)
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.IdentificationNormalized)
                .IsUnique()
                .HasFilter(
                    "[IdentificationNormalized] IS NOT NULL " +
                    "AND [IsDeleted] = 0")
                .HasDatabaseName("UX_People_Identification");
        });
    }
}
