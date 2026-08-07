using InterSanCarlos.Domain.Common;

namespace InterSanCarlos.Domain.Entities.Clubs;

public sealed class Club : AuditableEntity
{
    public Guid ClubId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string ShortName { get; set; } = string.Empty;

    public string? LegalName { get; set; }

    public string Slug { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateOnly? FoundedOn { get; set; }

    public string? LogoUrl { get; set; }

    public string? WebsiteUrl { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? Address { get; set; }

    public string? PrimaryColor { get; set; }

    public string? SecondaryColor { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Season> Seasons { get; set; } = [];

    public ICollection<Category> Categories { get; set; } = [];

    public ICollection<Team> Teams { get; set; } = [];

    public ICollection<Competition> Competitions { get; set; } = [];
}
