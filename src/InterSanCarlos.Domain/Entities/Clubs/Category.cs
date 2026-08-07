using InterSanCarlos.Domain.Common;
using InterSanCarlos.Domain.Enums;

namespace InterSanCarlos.Domain.Entities.Clubs;

public sealed class Category : AuditableEntity
{
    public Guid CategoryId { get; set; }

    public Guid ClubId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public short? MinimumAge { get; set; }

    public short? MaximumAge { get; set; }

    public CategoryGender Gender { get; set; } = CategoryGender.Mixed;

    public bool IsActive { get; set; } = true;

    public Club Club { get; set; } = null!;

    public ICollection<TeamSeason> TeamSeasons { get; set; } = [];

    public ICollection<Competition> Competitions { get; set; } = [];
}
