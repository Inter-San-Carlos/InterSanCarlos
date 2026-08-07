using InterSanCarlos.Domain.Common;
using InterSanCarlos.Domain.Entities.Football;

namespace InterSanCarlos.Domain.Entities.Clubs;

public sealed class TeamSeason : AuditableEntity
{
    public Guid TeamSeasonId { get; set; }

    public Guid TeamId { get; set; }

    public Guid SeasonId { get; set; }

    public Guid CategoryId { get; set; }

    public string? DisplayName { get; set; }

    public string? HomeJerseyColor { get; set; }

    public string? AwayJerseyColor { get; set; }

    public bool IsActive { get; set; } = true;

    public Team Team { get; set; } = null!;

    public Season Season { get; set; } = null!;

    public Category Category { get; set; } = null!;

    public ICollection<PlayerTeamMembership> PlayerTeamMemberships { get; set; } = [];
}
