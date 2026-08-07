using InterSanCarlos.Domain.Entities.Football;
using InterSanCarlos.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.Football;

internal sealed class PlayerTeamMembershipConfiguration
    : IEntityTypeConfiguration<PlayerTeamMembership>
{
    public void Configure(EntityTypeBuilder<PlayerTeamMembership> builder)
    {
        builder.ToTable(
            "PlayerTeamMemberships",
            "Football",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_PlayerTeamMemberships_DateRange",
                    "[EndDate] IS NULL OR [EndDate] >= [StartDate]");

                table.HasCheckConstraint(
                    "CK_PlayerTeamMemberships_JerseyNumber",
                    "[JerseyNumber] IS NULL OR [JerseyNumber] BETWEEN 1 AND 99");
            });

        builder.HasKey(x => x.PlayerTeamMembershipId);

        builder.Property(x => x.PlayerTeamMembershipId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(x => x.JerseyNumber)
            .HasColumnType("tinyint");

        builder.Property(x => x.RegistrationNumber)
            .HasMaxLength(50);

        builder.Property(x => x.Status)
            .HasConversion<byte>()
            .HasColumnType("tinyint");

        builder.Property(x => x.Notes)
            .HasMaxLength(1000);

        builder.HasIndex(x => new { x.PlayerId, x.TeamSeasonId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_PlayerTeamMemberships_Player_TeamSeason");

        builder.HasIndex(x => new { x.TeamSeasonId, x.JerseyNumber })
            .IsUnique()
            .HasFilter(
                "[IsDeleted] = 0 " +
                "AND [EndDate] IS NULL " +
                "AND [JerseyNumber] IS NOT NULL")
            .HasDatabaseName(
                "UX_PlayerTeamMemberships_TeamSeason_JerseyNumber_Active");

        builder.HasOne(x => x.Player)
            .WithMany(x => x.TeamMemberships)
            .HasForeignKey(x => x.PlayerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.TeamSeason)
            .WithMany(x => x.PlayerTeamMemberships)
            .HasForeignKey(x => x.TeamSeasonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ConfigureAuditableEntity();

        builder.HasQueryFilter(
            x => !x.IsDeleted
                && !x.Player.IsDeleted
                && !x.Player.Person.IsDeleted
                && !x.TeamSeason.IsDeleted);
    }
}
