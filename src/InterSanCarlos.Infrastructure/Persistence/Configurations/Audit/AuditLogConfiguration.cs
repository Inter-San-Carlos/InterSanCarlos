using InterSanCarlos.Domain.Entities.Audit;
using InterSanCarlos.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.Audit;

internal sealed class AuditLogConfiguration
    : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> entity)
    {
        entity.ToTable(
            "AuditLogs",
            "Audit",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_AuditLogs_OldValuesJson",
                    "[OldValuesJson] IS NULL OR ISJSON([OldValuesJson]) = 1");

                table.HasCheckConstraint(
                    "CK_AuditLogs_NewValuesJson",
                    "[NewValuesJson] IS NULL OR ISJSON([NewValuesJson]) = 1");
            });

        entity.HasKey(x => x.AuditLogId);

        entity.Property(x => x.AuditLogId)
            .ValueGeneratedOnAdd();

        entity.Property(x => x.Action)
            .HasMaxLength(100)
            .IsUnicode(false)
            .IsRequired();

        entity.Property(x => x.SchemaName)
            .HasMaxLength(128);

        entity.Property(x => x.TableName)
            .HasMaxLength(128)
            .IsRequired();

        entity.Property(x => x.RecordId)
            .HasMaxLength(100);

        entity.Property(x => x.OldValuesJson)
            .HasColumnType("nvarchar(max)");

        entity.Property(x => x.NewValuesJson)
            .HasColumnType("nvarchar(max)");

        entity.Property(x => x.IpAddressMasked)
            .HasMaxLength(64)
            .IsUnicode(false);

        entity.Property(x => x.OccurredAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasIndex(x => x.OccurredAtUtc)
            .HasDatabaseName("IX_AuditLogs_OccurredAtUtc");

        entity.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_AuditLogs_UserId");

        entity.HasIndex(x => x.CorrelationId)
            .HasDatabaseName("IX_AuditLogs_CorrelationId");

        entity.HasIndex(x => new
            {
                x.SchemaName,
                x.TableName,
                x.RecordId
            })
            .HasDatabaseName("IX_AuditLogs_Record");
    }
}
