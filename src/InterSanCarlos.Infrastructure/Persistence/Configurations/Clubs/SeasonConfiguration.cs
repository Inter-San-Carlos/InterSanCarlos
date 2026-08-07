using InterSanCarlos.Domain.Entities.Clubs;
using InterSanCarlos.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.Clubs;

internal sealed class SeasonConfiguration : IEntityTypeConfiguration<Season>
{
    public void Configure(EntityTypeBuilder<Season> builder)
    {
        builder.ToTable(
            "Seasons",
            "Club",
            table => table.HasCheckConstraint(
                "CK_Seasons_DateRange",
                "[EndDate] >= [StartDate]"));

        builder.HasKey(x => x.SeasonId);

        builder.Property(x => x.SeasonId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(x => x.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(x => new { x.ClubId, x.Name })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_Seasons_Club_Name");

        builder.HasIndex(x => new { x.ClubId, x.IsCurrent })
            .IsUnique()
            .HasFilter("[IsCurrent] = 1 AND [IsDeleted] = 0")
            .HasDatabaseName("UX_Seasons_Club_Current");

        builder.HasOne(x => x.Club)
            .WithMany(x => x.Seasons)
            .HasForeignKey(x => x.ClubId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ConfigureAuditableEntity();
    }
}
