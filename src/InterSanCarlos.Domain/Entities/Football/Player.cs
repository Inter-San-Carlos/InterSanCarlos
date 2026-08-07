using InterSanCarlos.Domain.Common;
using InterSanCarlos.Domain.Entities.People;
using InterSanCarlos.Domain.Enums;

namespace InterSanCarlos.Domain.Entities.Football;

public sealed class Player : AuditableEntity
{
    public Guid PlayerId { get; set; }

    public Guid PersonId { get; set; }

    public Guid? PrimaryPositionId { get; set; }

    public Guid? SecondaryPositionId { get; set; }

    public DominantFoot DominantFoot { get; set; } = DominantFoot.Unknown;

    public PlayerStatus Status { get; set; } = PlayerStatus.Pending;

    public DateOnly? JoinedDate { get; set; }

    public string? PublicName { get; set; }

    public string? PhotoUrl { get; set; }

    public bool IsPublic { get; set; }

    public bool IsActive { get; set; } = true;

    public Person Person { get; set; } = null!;

    public Position? PrimaryPosition { get; set; }

    public Position? SecondaryPosition { get; set; }

    public ICollection<PlayerTeamMembership> TeamMemberships { get; set; } = [];

    public ICollection<GuardianPlayerLink> GuardianPlayerLinks { get; set; } = [];

    public ICollection<PlayerPrivacyConsent> PlayerPrivacyConsents { get; set; } = [];
}
