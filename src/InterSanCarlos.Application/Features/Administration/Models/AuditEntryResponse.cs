namespace InterSanCarlos.Application.Features.Administration.Models;

public sealed record AuditEntryResponse(
    long AuditLogId,
    string EntryId,
    string Source,
    string Action,
    string? SchemaName,
    string TableName,
    string? RecordId,
    string? UserEmail,
    string? IpAddressMasked,
    Guid CorrelationId,
    DateTimeOffset OccurredAtUtc,
    string? OldValuesJson,
    string? NewValuesJson,
    bool? WasSuccessful,
    int? RiskScore);
