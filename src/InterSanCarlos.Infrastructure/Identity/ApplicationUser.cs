using InterSanCarlos.Domain.Entities.People;
using Microsoft.AspNetCore.Identity;

namespace InterSanCarlos.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public Guid PersonId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public DateTimeOffset? LastLoginAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public Person Person { get; set; } = null!;
}
