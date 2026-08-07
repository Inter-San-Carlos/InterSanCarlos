using InterSanCarlos.Domain.Common;
using InterSanCarlos.Domain.Entities.Clubs;
using InterSanCarlos.Domain.Enums;

namespace InterSanCarlos.Domain.Entities.Football;

public sealed class PlayerTeamMembership : AuditableEntity
{
    public Guid PlayerTeamMembershipId { get; set; }

    public Guid PlayerId { get; set; }

    public Guid TeamSeasonId { get; set; }

    public byte? JerseyNumber { get; set; }

    public string? RegistrationNumber { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public TeamMembershipStatus Status { get; set; } =
        TeamMembershipStatus.Pending;

    public bool IsCaptain { get; set; }

    public bool IsLoan { get; set; }

    public string? Notes { get; set; }

    public Player Player { get; set; } = null!;

    public TeamSeason TeamSeason { get; set; } = null!;
}
