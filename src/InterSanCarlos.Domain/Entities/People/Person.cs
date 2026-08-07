using InterSanCarlos.Domain.Common;
using InterSanCarlos.Domain.Entities.Football;

namespace InterSanCarlos.Domain.Entities.People;

public sealed class Person : AuditableEntity
{
    public Guid PersonId { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName1 { get; set; } = string.Empty;

    public string? LastName2 { get; set; }

    public string? Identification { get; set; }

    public string? IdentificationNormalized { get; set; }

    public DateOnly? BirthDate { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? Nationality { get; set; }

    public string? Address { get; set; }

    public bool IsActive { get; set; } = true;

    public Player? Player { get; set; }

    public ICollection<GuardianPlayerLink> GuardianPlayerLinks { get; set; } = [];

    public ICollection<PlayerPrivacyConsent> GrantedPrivacyConsents { get; set; } = [];
}
