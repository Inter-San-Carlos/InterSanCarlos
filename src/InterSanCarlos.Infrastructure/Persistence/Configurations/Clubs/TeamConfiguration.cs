using InterSanCarlos.Domain.Entities.Clubs;
using InterSanCarlos.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.Clubs;

internal sealed class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("Teams", "Club");

        builder.HasKey(x => x.TeamId);

        builder.Property(x => x.TeamId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(x => x.Code)
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.ShortName)
            .HasMaxLength(60);

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.LogoUrl)
            .HasMaxLength(500);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(x => new { x.ClubId, x.Code })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_Teams_Club_Code");

        builder.HasIndex(x => new { x.ClubId, x.Name })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_Teams_Club_Name");

        builder.HasOne(x => x.Club)
            .WithMany(x => x.Teams)
            .HasForeignKey(x => x.ClubId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ConfigureAuditableEntity();
    }
}
