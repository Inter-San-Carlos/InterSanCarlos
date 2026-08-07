using InterSanCarlos.Domain.Common;

namespace InterSanCarlos.Domain.Entities.Clubs;

public sealed class Season : AuditableEntity
{
    public Guid SeasonId { get; set; }

    public Guid ClubId { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public bool IsCurrent { get; set; }

    public bool IsActive { get; set; } = true;

    public Club Club { get; set; } = null!;

    public ICollection<TeamSeason> TeamSeasons { get; set; } = [];

    public ICollection<Competition> Competitions { get; set; } = [];
}
