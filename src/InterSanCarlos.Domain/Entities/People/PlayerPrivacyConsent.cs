using InterSanCarlos.Domain.Entities.Football;
using InterSanCarlos.Domain.Enums;

namespace InterSanCarlos.Domain.Entities.People;

public sealed class PlayerPrivacyConsent
{
    public Guid PlayerPrivacyConsentId { get; set; }

    public Guid PlayerId { get; set; }

    public PrivacyConsentType ConsentType { get; set; } =
        PrivacyConsentType.PublicProfile;

    public Guid GrantedByPersonId { get; set; }

    public DateTimeOffset GrantedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? ExpiresAtUtc { get; set; }

    public DateTimeOffset? RevokedAtUtc { get; set; }

    public string? EvidenceDocumentUrl { get; set; }

    public string? Notes { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public Guid? CreatedByUserId { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public Player Player { get; set; } = null!;

    public Person GrantedByPerson { get; set; } = null!;
}
