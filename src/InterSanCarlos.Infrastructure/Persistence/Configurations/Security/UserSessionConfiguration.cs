using InterSanCarlos.Domain.Entities.Security;
using InterSanCarlos.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.Security;

internal sealed class UserSessionConfiguration
    : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> entity)
    {
        entity.ToTable(
            "UserSessions",
            "Security",
            table =>
            {
                table.HasCheckConstraint(
                    "CK_UserSessions_Expiration",
                    "[ExpiresAtUtc] > [IssuedAtUtc]");

                table.HasCheckConstraint(
                    "CK_UserSessions_LastActivity",
                    "[LastActivityAtUtc] >= [IssuedAtUtc]");

                table.HasCheckConstraint(
                    "CK_UserSessions_Revocation",
                    "[RevokedAtUtc] IS NULL OR [RevokedAtUtc] >= [IssuedAtUtc]");
            });

        entity.HasKey(x => x.UserSessionId);

        entity.Property(x => x.UserSessionId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        entity.Property(x => x.SessionKeyHash)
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

        entity.Property(x => x.RiskLevel)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsUnicode(false);

        entity.Property(x => x.IssuedAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        entity.Property(x => x.LastActivityAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        entity.Property(x => x.RevocationReason)
            .HasMaxLength(500);

        entity.Property(x => x.RowVersion)
            .IsRowVersion();

        entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.RevokedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        entity.HasIndex(x => x.SessionKeyHash)
            .IsUnique()
            .HasDatabaseName("UX_UserSessions_SessionKeyHash");

        entity.HasIndex(
                x => new
                {
                    x.UserId,
                    x.RevokedAtUtc,
                    x.ExpiresAtUtc
                })
            .HasDatabaseName("IX_UserSessions_User_Status");

        entity.HasIndex(x => x.ExpiresAtUtc)
            .HasDatabaseName("IX_UserSessions_ExpiresAtUtc");
    }
}
