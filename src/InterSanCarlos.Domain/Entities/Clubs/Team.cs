using InterSanCarlos.Domain.Common;

namespace InterSanCarlos.Domain.Entities.Clubs;

public sealed class Team : AuditableEntity
{
    public Guid TeamId { get; set; }

    public Guid ClubId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? ShortName { get; set; }

    public string? Description { get; set; }

    public string? LogoUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public Club Club { get; set; } = null!;

    public ICollection<TeamSeason> TeamSeasons { get; set; } = [];
}
