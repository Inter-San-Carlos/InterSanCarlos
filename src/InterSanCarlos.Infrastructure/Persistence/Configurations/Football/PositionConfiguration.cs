using InterSanCarlos.Domain.Entities.Football;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.Football;

internal sealed class PositionConfiguration : IEntityTypeConfiguration<Position>
{
    public void Configure(EntityTypeBuilder<Position> builder)
    {
        builder.ToTable("Positions", "Football");

        builder.HasKey(x => x.PositionId);

        builder.Property(x => x.PositionId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(x => x.Code)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Abbreviation)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(x => x.DisplayOrder)
            .HasColumnType("smallint");

        builder.Property(x => x.IsActive)
            .HasDefaultValue(true);

        builder.Property(x => x.CreatedAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasIndex(x => x.Code)
            .IsUnique()
            .HasDatabaseName("UX_Positions_Code");

        builder.HasIndex(x => x.Name)
            .IsUnique()
            .HasDatabaseName("UX_Positions_Name");
    }
}
