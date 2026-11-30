namespace AucaExamPortal.Domain.Auditing;

// Audit entries are append only. There is deliberately no method that changes one after it is created, except
// sealing it into the chain once, which records its place and hash.
public sealed class AuditEntry
{
    public const int MaxIpAddressLength = 45;
    public const int MaxRequestIdLength = 64;

    private AuditEntry()
    {
        Action = string.Empty;
        EntityType = string.Empty;
        EntityId = string.Empty;
    }

    public AuditEntry(
        DateTimeOffset occurredAt, string? userId, string? userName, string action, string entityType, string entityId, string? details,
        string? ipAddress = null, string? requestId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);

        OccurredAt = occurredAt;
        UserId = userId;
        UserName = userName;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        Details = details;
        IpAddress = ipAddress?.Length > MaxIpAddressLength ? ipAddress[..MaxIpAddressLength] : ipAddress;
        RequestId = requestId?.Length > MaxRequestIdLength ? requestId[..MaxRequestIdLength] : requestId;
    }

    public long Id { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public string? UserId { get; private set; }

    // Stored as it was at the time, so the log still reads correctly after a user is renamed or removed.
    public string? UserName { get; private set; }

    public string Action { get; private set; }

    public string EntityType { get; private set; }

    public string EntityId { get; private set; }

    public string? Details { get; private set; }

    // Where the request came from, so an action from a stolen account can be told apart from its owner's.
    public string? IpAddress { get; private set; }

    // Matches the request in the server log.
    public string? RequestId { get; private set; }

    public long? ChainPosition { get; private set; }

    public string? PreviousHash { get; private set; }

    public string? Hash { get; private set; }

    public void Seal(long position, string previousHash)
    {
        if (Hash is not null) { throw new InvalidOperationException("This audit entry is already sealed."); }
        ChainPosition = position;
        PreviousHash = previousHash;
        Hash = ComputeHash();
    }

    public bool HasValidHash() => Hash is not null && Hash == ComputeHash();

    private string ComputeHash() => AuditChain.ComputeHash(this);
}
