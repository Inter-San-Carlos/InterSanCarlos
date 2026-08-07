using InterSanCarlos.Domain.Entities.Security;
using InterSanCarlos.Infrastructure.Identity;
using InterSanCarlos.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.Security;

internal sealed class UserTeamScopeConfiguration
    : IEntityTypeConfiguration<UserTeamScope>
{
    public void Configure(EntityTypeBuilder<UserTeamScope> entity)
    {
        entity.ToTable(
            "UserTeamScopes",
            "Security",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_UserTeamScopes_Validity",
                    "[ValidToUtc] IS NULL OR [ValidToUtc] > [ValidFromUtc]");
            });

        entity.HasKey(x => x.UserTeamScopeId);

        entity.Property(x => x.UserTeamScopeId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        entity.Property(x => x.ValidFromUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        entity.Property(x => x.IsActive)
            .HasDefaultValue(true);

        entity.Property(x => x.Notes)
            .HasMaxLength(500);

        entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(x => x.TeamSeason)
            .WithMany()
            .HasForeignKey(x => x.TeamSeasonId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasIndex(
                x => new
                {
                    x.UserId,
                    x.TeamSeasonId,
                    x.ValidFromUtc
                })
            .IsUnique()
            .HasDatabaseName("UX_UserTeamScopes_History");

        entity.HasIndex(
                x => new
                {
                    x.UserId,
                    x.TeamSeasonId
                })
            .IsUnique()
            .HasFilter("[IsActive] = 1 AND [IsDeleted] = 0")
            .HasDatabaseName("UX_UserTeamScopes_Active");

        entity.HasIndex(
                x => new
                {
                    x.TeamSeasonId,
                    x.IsActive
                })
            .HasDatabaseName("IX_UserTeamScopes_TeamSeason_IsActive");

        entity.ConfigureAuditableEntity();

        entity.HasQueryFilter(
            x => !x.IsDeleted && !x.TeamSeason.IsDeleted);
    }
}
