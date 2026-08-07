using InterSanCarlos.Domain.Common;
using InterSanCarlos.Domain.Enums;

namespace InterSanCarlos.Domain.Entities.Clubs;

public sealed class Competition : AuditableEntity
{
    public Guid CompetitionId { get; set; }

    public Guid ClubId { get; set; }

    public Guid SeasonId { get; set; }

    public Guid? CategoryId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? ShortName { get; set; }

    public string? Organizer { get; set; }

    public CompetitionType Type { get; set; } = CompetitionType.League;

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public bool IsPublic { get; set; }

    public bool IsActive { get; set; } = true;

    public Club Club { get; set; } = null!;

    public Season Season { get; set; } = null!;

    public Category? Category { get; set; }
}
