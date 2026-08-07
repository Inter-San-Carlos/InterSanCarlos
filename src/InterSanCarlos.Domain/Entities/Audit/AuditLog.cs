namespace InterSanCarlos.Domain.Entities.Audit;

public sealed class AuditLog
{
    public long AuditLogId { get; set; }

    public Guid? UserId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string? SchemaName { get; set; }

    public string TableName { get; set; } = string.Empty;

    public string? RecordId { get; set; }

    public string? OldValuesJson { get; set; }

    public string? NewValuesJson { get; set; }

    public string? IpAddressMasked { get; set; }

    public Guid CorrelationId { get; set; }

    public DateTimeOffset OccurredAtUtc { get; set; } =
        DateTimeOffset.UtcNow;
}
