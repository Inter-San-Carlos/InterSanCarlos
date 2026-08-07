using InterSanCarlos.Domain.Entities.Security;
using InterSanCarlos.Infrastructure.Identity;
using InterSanCarlos.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.Security;

internal sealed class UserClubScopeConfiguration
    : IEntityTypeConfiguration<UserClubScope>
{
    public void Configure(EntityTypeBuilder<UserClubScope> entity)
    {
        entity.ToTable(
            "UserClubScopes",
            "Security",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_UserClubScopes_Validity",
                    "[ValidToUtc] IS NULL OR [ValidToUtc] > [ValidFromUtc]");
            });

        entity.HasKey(x => x.UserClubScopeId);

        entity.Property(x => x.UserClubScopeId)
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

        entity.HasOne(x => x.Club)
            .WithMany()
            .HasForeignKey(x => x.ClubId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasIndex(
                x => new
                {
                    x.UserId,
                    x.ClubId,
                    x.ValidFromUtc
                })
            .IsUnique()
            .HasDatabaseName("UX_UserClubScopes_History");

        entity.HasIndex(
                x => new
                {
                    x.UserId,
                    x.ClubId
                })
            .IsUnique()
            .HasFilter("[IsActive] = 1 AND [IsDeleted] = 0")
            .HasDatabaseName("UX_UserClubScopes_Active");

        entity.HasIndex(
                x => new
                {
                    x.ClubId,
                    x.IsActive
                })
            .HasDatabaseName("IX_UserClubScopes_Club_IsActive");

        entity.ConfigureAuditableEntity();

        entity.HasQueryFilter(x => !x.IsDeleted && !x.Club.IsDeleted);
    }
}
