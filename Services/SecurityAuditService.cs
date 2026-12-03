using Dapper;
using DiveMarketplace.Data;

namespace DiveMarketplace.Services;

public sealed partial class SecurityAuditService(SqlConnectionFactory factory, ILogger<SecurityAuditService> logger)
{
    private static readonly HashSet<string> Outcomes = ["Succeeded", "Denied", "Failed"];

    public async Task RecordAsync(
        int? actorUserId,
        string eventType,
        string entityType,
        string? entityId,
        string outcome = "Succeeded",
        CancellationToken cancellationToken = default)
    {
        if (!Outcomes.Contains(outcome)) throw new ArgumentOutOfRangeException(nameof(outcome));
        if (eventType.Length > 100 || entityType.Length > 100 || entityId?.Length > 100)
            throw new ArgumentException("Audit event identifiers exceed their permitted length.");

        await using var connection = factory.CreateConnection();
        var command = new CommandDefinition("""
            INSERT dbo.SecurityAuditEvents(ActorUserId,EventType,EntityType,EntityId,Outcome)
            VALUES(@actorUserId,@eventType,@entityType,@entityId,@outcome)
            """, new { actorUserId, eventType, entityType, entityId, outcome }, cancellationToken: cancellationToken);
        await connection.ExecuteAsync(command);
        AuditRecorded(logger, eventType, entityType, entityId, outcome);
    }

    [LoggerMessage(2001, LogLevel.Information, "Security audit event {EventType} for {EntityType} {EntityId} had outcome {Outcome}")]
    private static partial void AuditRecorded(ILogger logger, string eventType, string entityType, string? entityId, string outcome);
}
