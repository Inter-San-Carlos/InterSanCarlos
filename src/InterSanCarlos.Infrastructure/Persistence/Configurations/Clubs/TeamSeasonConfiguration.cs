using InterSanCarlos.Domain.Entities.Clubs;
using InterSanCarlos.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.Clubs;

internal sealed class TeamSeasonConfiguration : IEntityTypeConfiguration<TeamSeason>
{
    public void Configure(EntityTypeBuilder<TeamSeason> builder)
    {
        builder.ToTable("TeamSeasons", "Club");

        builder.HasKey(x => x.TeamSeasonId);

        builder.Property(x => x.TeamSeasonId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(x => x.DisplayName)
            .HasMaxLength(150);

        builder.Property(x => x.HomeJerseyColor)
            .HasMaxLength(50);

        builder.Property(x => x.AwayJerseyColor)
            .HasMaxLength(50);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(x => new { x.TeamId, x.SeasonId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_TeamSeasons_Team_Season");

        builder.HasIndex(x => new { x.SeasonId, x.CategoryId })
            .HasDatabaseName("IX_TeamSeasons_Season_Category");

        builder.HasOne(x => x.Team)
            .WithMany(x => x.TeamSeasons)
            .HasForeignKey(x => x.TeamId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Season)
            .WithMany(x => x.TeamSeasons)
            .HasForeignKey(x => x.SeasonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Category)
            .WithMany(x => x.TeamSeasons)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ConfigureAuditableEntity();
    }
}
