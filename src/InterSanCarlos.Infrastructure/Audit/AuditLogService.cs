using System.Text.Json;
using InterSanCarlos.Application.Features.Authentication.Models;
using InterSanCarlos.Domain.Entities.Audit;
using InterSanCarlos.Infrastructure.Authentication;
using InterSanCarlos.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;

namespace InterSanCarlos.Infrastructure.Audit;

public sealed class AuditLogService
{
    private static readonly JsonSerializerOptions SerializerOptions =
        new(JsonSerializerDefaults.Web);

    private readonly InterSanCarlosDbContext _dbContext;
    private readonly ILogger<AuditLogService> _logger;

    public AuditLogService(
        InterSanCarlosDbContext dbContext,
        ILogger<AuditLogService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task LogAsync(
        Guid? userId,
        string action,
        string? schemaName,
        string tableName,
        string? recordId,
        object? oldValues,
        object? newValues,
        LoginClientContext clientContext,
        CancellationToken cancellationToken = default)
    {
        _dbContext.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Action = action,
            SchemaName = schemaName,
            TableName = tableName,
            RecordId = recordId,
            OldValuesJson = Serialize(oldValues),
            NewValuesJson = Serialize(newValues),
            IpAddressMasked = ClientSecurityData.MaskIpAddress(
                clientContext.IpAddress),
            CorrelationId = clientContext.CorrelationId,
            OccurredAtUtc = DateTimeOffset.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogWarning(
            "SECURITY_AUDIT Action={Action} ActorUserId={ActorUserId} Table={TableName} RecordId={RecordId} CorrelationId={CorrelationId}.",
            action,
            userId,
            tableName,
            recordId,
            clientContext.CorrelationId);
    }

    private static string? Serialize(object? value)
    {
        return value is null
            ? null
            : JsonSerializer.Serialize(value, SerializerOptions);
    }
}
