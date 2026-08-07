using InterSanCarlos.Domain.Common;
using InterSanCarlos.Domain.Entities.Clubs;

namespace InterSanCarlos.Domain.Entities.Security;

public sealed class UserClubScope : AuditableEntity
{
    public Guid UserClubScopeId { get; set; }

    public Guid UserId { get; set; }

    public Guid ClubId { get; set; }

    public DateTimeOffset ValidFromUtc { get; set; } =
        DateTimeOffset.UtcNow;

    public DateTimeOffset? ValidToUtc { get; set; }

    public bool IsActive { get; set; } = true;

    public string? Notes { get; set; }

    public Club Club { get; set; } = null!;
}
