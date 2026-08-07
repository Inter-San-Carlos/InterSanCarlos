using InterSanCarlos.Domain.Entities.Clubs;
using InterSanCarlos.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.Clubs;

internal sealed class CompetitionConfiguration : IEntityTypeConfiguration<Competition>
{
    public void Configure(EntityTypeBuilder<Competition> builder)
    {
        builder.ToTable(
            "Competitions",
            "Club",
            table => table.HasCheckConstraint(
                "CK_Competitions_DateRange",
                "[StartDate] IS NULL OR [EndDate] IS NULL OR [EndDate] >= [StartDate]"));

        builder.HasKey(x => x.CompetitionId);

        builder.Property(x => x.CompetitionId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(x => x.Name)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.ShortName)
            .HasMaxLength(60);

        builder.Property(x => x.Organizer)
            .HasMaxLength(150);

        builder.Property(x => x.Type)
            .HasConversion<byte>()
            .HasColumnType("tinyint");

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(x => new { x.ClubId, x.SeasonId, x.Name })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_Competitions_Club_Season_Name");

        builder.HasIndex(x => new { x.SeasonId, x.CategoryId })
            .HasDatabaseName("IX_Competitions_Season_Category");

        builder.HasOne(x => x.Club)
            .WithMany(x => x.Competitions)
            .HasForeignKey(x => x.ClubId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Season)
            .WithMany(x => x.Competitions)
            .HasForeignKey(x => x.SeasonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Category)
            .WithMany(x => x.Competitions)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ConfigureAuditableEntity();
    }
}
