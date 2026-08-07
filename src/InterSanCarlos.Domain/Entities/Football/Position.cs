namespace InterSanCarlos.Domain.Entities.Football;

public sealed class Position
{
    public Guid PositionId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Abbreviation { get; set; } = string.Empty;

    public short DisplayOrder { get; set; }

    public bool IsGoalkeeper { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public byte[] RowVersion { get; set; } = [];

    public ICollection<Player> PrimaryPlayers { get; set; } = [];

    public ICollection<Player> SecondaryPlayers { get; set; } = [];
}
