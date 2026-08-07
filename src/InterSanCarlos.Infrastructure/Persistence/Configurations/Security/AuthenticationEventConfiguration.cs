using InterSanCarlos.Domain.Entities.Security;
using InterSanCarlos.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.Security;

internal sealed class AuthenticationEventConfiguration
    : IEntityTypeConfiguration<AuthenticationEvent>
{
    public void Configure(EntityTypeBuilder<AuthenticationEvent> entity)
    {
        entity.ToTable(
            "AuthenticationEvents",
            "Security",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_AuthenticationEvents_RiskScore",
                    "[RiskScore] >= 0 AND [RiskScore] <= 100");
            });

        entity.HasKey(x => x.AuthenticationEventId);

        entity.Property(x => x.AuthenticationEventId)
            .ValueGeneratedOnAdd();

        entity.Property(x => x.EventType)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsUnicode(false)
            .IsRequired();

        entity.Property(x => x.FailureReason)
            .HasMaxLength(500);

        entity.Property(x => x.IpAddressMasked)
            .HasMaxLength(64)
            .IsUnicode(false);

        entity.Property(x => x.DeviceFingerprintHash)
            .HasMaxLength(128)
            .IsUnicode(false);

        entity.Property(x => x.OccurredAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasIndex(
                x => new
                {
                    x.UserId,
                    x.OccurredAtUtc
                })
            .HasDatabaseName("IX_AuthenticationEvents_User_Date");

        entity.HasIndex(x => x.CorrelationId)
            .HasDatabaseName("IX_AuthenticationEvents_CorrelationId");

        entity.HasIndex(
                x => new
                {
                    x.EventType,
                    x.WasSuccessful,
                    x.OccurredAtUtc
                })
            .HasDatabaseName("IX_AuthenticationEvents_Type_Result_Date");
    }
}
