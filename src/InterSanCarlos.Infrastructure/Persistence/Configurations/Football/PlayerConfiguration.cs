using InterSanCarlos.Domain.Entities.Football;
using InterSanCarlos.Infrastructure.Persistence.Configurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.Football;

internal sealed class PlayerConfiguration : IEntityTypeConfiguration<Player>
{
    public void Configure(EntityTypeBuilder<Player> builder)
    {
        builder.ToTable(
            "Players",
            "Football",
            table => table.HasCheckConstraint(
                "CK_Players_DifferentPositions",
                "[PrimaryPositionId] IS NULL OR [SecondaryPositionId] IS NULL " +
                "OR [PrimaryPositionId] <> [SecondaryPositionId]"));

        builder.HasKey(x => x.PlayerId);

        builder.Property(x => x.PlayerId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(x => x.PublicName)
            .HasMaxLength(150);

        builder.Property(x => x.PhotoUrl)
            .HasMaxLength(500);

        builder.Property(x => x.DominantFoot)
            .HasConversion<byte>()
            .HasColumnType("tinyint");

        builder.Property(x => x.Status)
            .HasConversion<byte>()
            .HasColumnType("tinyint");

        builder.Property(x => x.IsPublic)
            .HasDefaultValue(false);

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.HasIndex(x => x.PersonId)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0")
            .HasDatabaseName("UX_Players_PersonId");

        builder.HasOne(x => x.Person)
            .WithOne(x => x.Player)
            .HasForeignKey<Player>(x => x.PersonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.PrimaryPosition)
            .WithMany(x => x.PrimaryPlayers)
            .HasForeignKey(x => x.PrimaryPositionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.SecondaryPosition)
            .WithMany(x => x.SecondaryPlayers)
            .HasForeignKey(x => x.SecondaryPositionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ConfigureAuditableEntity();

        builder.HasQueryFilter(x => !x.IsDeleted && !x.Person.IsDeleted);
    }
}
