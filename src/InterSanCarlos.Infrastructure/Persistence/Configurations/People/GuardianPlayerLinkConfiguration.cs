using InterSanCarlos.Domain.Entities.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.People;

internal sealed class GuardianPlayerLinkConfiguration
    : IEntityTypeConfiguration<GuardianPlayerLink>
{
    public void Configure(EntityTypeBuilder<GuardianPlayerLink> builder)
    {
        builder.ToTable(
            "GuardianPlayerLinks",
            "Person",
            table => table.HasCheckConstraint(
                "CK_GuardianPlayerLinks_ValidRange",
                "[ValidTo] IS NULL OR [ValidTo] >= [ValidFrom]"));

        builder.HasKey(x => x.GuardianPlayerLinkId);

        builder.Property(x => x.GuardianPlayerLinkId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(x => x.RelationshipType)
            .HasConversion<byte>()
            .HasColumnType("tinyint");

        builder.Property(x => x.Status)
            .HasConversion<byte>()
            .HasColumnType("tinyint");

        builder.Property(x => x.ValidFrom)
            .HasColumnType("date");

        builder.Property(x => x.ValidTo)
            .HasColumnType("date");

        builder.Property(x => x.Notes)
            .HasMaxLength(1000);

        builder.Property(x => x.CreatedAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasIndex(x => new { x.GuardianPersonId, x.PlayerId })
            .IsUnique()
            .HasDatabaseName("UX_GuardianPlayerLinks_Guardian_Player");

        builder.HasOne(x => x.GuardianPerson)
            .WithMany(x => x.GuardianPlayerLinks)
            .HasForeignKey(x => x.GuardianPersonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Player)
            .WithMany(x => x.GuardianPlayerLinks)
            .HasForeignKey(x => x.PlayerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(
            x => !x.GuardianPerson.IsDeleted
                && !x.Player.IsDeleted
                && !x.Player.Person.IsDeleted);
    }
}
