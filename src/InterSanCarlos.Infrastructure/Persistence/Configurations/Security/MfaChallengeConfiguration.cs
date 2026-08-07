using InterSanCarlos.Domain.Entities.Security;
using InterSanCarlos.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.Security;

internal sealed class MfaChallengeConfiguration
    : IEntityTypeConfiguration<MfaChallenge>
{
    public void Configure(EntityTypeBuilder<MfaChallenge> entity)
    {
        entity.ToTable(
            "MfaChallenges",
            "Security",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_MfaChallenges_Expiration",
                    "[ExpiresAtUtc] > [CreatedAtUtc]");

                table.HasCheckConstraint(
                    "CK_MfaChallenges_FailedAttempts",
                    "[FailedAttempts] >= 0");

                table.HasCheckConstraint(
                    "CK_MfaChallenges_MaximumAttempts",
                    "[MaximumAttempts] BETWEEN 1 AND 10");

                table.HasCheckConstraint(
                    "CK_MfaChallenges_RiskScore",
                    "[RiskScore] >= 0 AND [RiskScore] <= 100");
            });

        entity.HasKey(x => x.MfaChallengeId);

        entity.Property(x => x.MfaChallengeId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        entity.Property(x => x.ChallengeType)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsUnicode(false)
            .IsRequired();

        entity.Property(x => x.ChallengeKeyHash)
            .HasMaxLength(128)
            .IsUnicode(false)
            .IsRequired();

        entity.Property(x => x.DeviceName)
            .HasMaxLength(150);

        entity.Property(x => x.DeviceFingerprintHash)
            .HasMaxLength(128)
            .IsUnicode(false);

        entity.Property(x => x.UserAgentHash)
            .HasMaxLength(128)
            .IsUnicode(false);

        entity.Property(x => x.IpAddressMasked)
            .HasMaxLength(64)
            .IsUnicode(false);

        entity.Property(x => x.FailedAttempts)
            .HasDefaultValue(0);

        entity.Property(x => x.MaximumAttempts)
            .HasDefaultValue(5);

        entity.Property(x => x.CreatedAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        entity.Property(x => x.RowVersion)
            .IsRowVersion();

        entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasIndex(x => x.ChallengeKeyHash)
            .IsUnique()
            .HasDatabaseName("UX_MfaChallenges_ChallengeKeyHash");

        entity.HasIndex(
                x => new
                {
                    x.UserId,
                    x.ExpiresAtUtc
                })
            .HasDatabaseName("IX_MfaChallenges_User_ExpiresAtUtc");

        entity.HasIndex(x => x.CorrelationId)
            .HasDatabaseName("IX_MfaChallenges_CorrelationId");
    }
}
