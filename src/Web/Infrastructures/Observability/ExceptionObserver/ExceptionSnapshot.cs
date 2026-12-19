namespace FTI.SQMS.Web.Infrastructures.Observability;

public sealed record ExceptionEntry
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N")[..8];
    public DateTimeOffset TimestampUtc { get; init; }
    public string ExceptionType { get; init; } = string.Empty;
    public string FullTypeName { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public string? InnerException { get; init; }
    public string? StackTrace { get; init; }
    public string Method { get; init; } = string.Empty;
    public string Path { get; init; } = string.Empty;
    public string? UserName { get; init; }
    public string? TraceId { get; init; }
}

public sealed record ExceptionGroupSummary
{
    public string ExceptionType { get; init; } = string.Empty;
    public string Path { get; init; } = string.Empty;
    public int Count { get; init; }
    public DateTimeOffset LastOccuredUtc { get; init; }
    public string LastMessage { get; init; } = string.Empty;
}

public sealed record ExceptionSnapshot
{
    public DateTimeOffset CollectedAtUtc { get; init; }
    public DateTimeOffset StartedAtUtc { get; init; }
    public long TotalExceptions { get; init; }
    public int UniqueTypeCount { get; init; }
    public DateTimeOffset? LastOccuredUtc { get; init; }
    public int BufferCount { get; init; }
    public int BufferCapacity { get; init; }
    public IReadOnlyList<ExceptionGroupSummary> TopExceptions { get; init; } = [];
    public IReadOnlyList<ExceptionEntry> RecentExceptions { get; init; } = [];
}