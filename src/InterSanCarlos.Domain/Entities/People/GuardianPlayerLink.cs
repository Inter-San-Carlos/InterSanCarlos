using InterSanCarlos.Domain.Entities.Football;
using InterSanCarlos.Domain.Enums;

namespace InterSanCarlos.Domain.Entities.People;

public sealed class GuardianPlayerLink
{
    public Guid GuardianPlayerLinkId { get; set; }

    public Guid GuardianPersonId { get; set; }

    public Guid PlayerId { get; set; }

    public GuardianRelationshipType RelationshipType { get; set; } =
        GuardianRelationshipType.LegalGuardian;

    public GuardianLinkStatus Status { get; set; } =
        GuardianLinkStatus.Pending;

    public bool CanViewProfile { get; set; }

    public bool CanViewAttendance { get; set; }

    public bool CanViewEvaluations { get; set; }

    public bool CanViewMedicalSummary { get; set; }

    public bool CanReceiveCommunications { get; set; }

    public DateTimeOffset? ApprovedAtUtc { get; set; }

    public Guid? ApprovedByUserId { get; set; }

    public DateOnly ValidFrom { get; set; }

    public DateOnly? ValidTo { get; set; }

    public string? Notes { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public byte[] RowVersion { get; set; } = [];

    public Person GuardianPerson { get; set; } = null!;

    public Player Player { get; set; } = null!;
}
