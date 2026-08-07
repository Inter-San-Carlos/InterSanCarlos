using InterSanCarlos.Domain.Common;
using InterSanCarlos.Domain.Entities.Clubs;

namespace InterSanCarlos.Domain.Entities.Security;

public sealed class UserTeamScope : AuditableEntity
{
    public Guid UserTeamScopeId { get; set; }

    public Guid UserId { get; set; }

    public Guid TeamSeasonId { get; set; }

    public DateTimeOffset ValidFromUtc { get; set; } =
        DateTimeOffset.UtcNow;

    public DateTimeOffset? ValidToUtc { get; set; }

    public bool IsActive { get; set; } = true;

    public string? Notes { get; set; }

    public TeamSeason TeamSeason { get; set; } = null!;
}
