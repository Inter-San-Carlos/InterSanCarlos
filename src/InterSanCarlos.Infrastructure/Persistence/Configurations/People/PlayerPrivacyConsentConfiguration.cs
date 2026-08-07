using InterSanCarlos.Domain.Entities.People;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterSanCarlos.Infrastructure.Persistence.Configurations.People;

internal sealed class PlayerPrivacyConsentConfiguration
    : IEntityTypeConfiguration<PlayerPrivacyConsent>
{
    public void Configure(EntityTypeBuilder<PlayerPrivacyConsent> builder)
    {
        builder.ToTable(
            "PlayerPrivacyConsents",
            "Person",
            table => table.HasCheckConstraint(
                "CK_PlayerPrivacyConsents_Validity",
                "([ExpiresAtUtc] IS NULL OR [ExpiresAtUtc] >= [GrantedAtUtc]) " +
                "AND ([RevokedAtUtc] IS NULL OR [RevokedAtUtc] >= [GrantedAtUtc])"));

        builder.HasKey(x => x.PlayerPrivacyConsentId);

        builder.Property(x => x.PlayerPrivacyConsentId)
            .HasDefaultValueSql("NEWSEQUENTIALID()");

        builder.Property(x => x.ConsentType)
            .HasConversion<byte>()
            .HasColumnType("tinyint");

        builder.Property(x => x.GrantedAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.Property(x => x.EvidenceDocumentUrl)
            .HasMaxLength(500);

        builder.Property(x => x.Notes)
            .HasMaxLength(1000);

        builder.Property(x => x.CreatedAtUtc)
            .HasDefaultValueSql("SYSUTCDATETIME()");

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        builder.HasIndex(x => new { x.PlayerId, x.ConsentType })
            .HasDatabaseName("IX_PlayerPrivacyConsents_Player_ConsentType");

        builder.HasOne(x => x.Player)
            .WithMany(x => x.PlayerPrivacyConsents)
            .HasForeignKey(x => x.PlayerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.GrantedByPerson)
            .WithMany(x => x.GrantedPrivacyConsents)
            .HasForeignKey(x => x.GrantedByPersonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(
            x => !x.Player.IsDeleted
                && !x.Player.Person.IsDeleted
                && !x.GrantedByPerson.IsDeleted);
    }
}
