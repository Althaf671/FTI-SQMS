namespace FTI.SQMS.Web.Infrastructures.Observability;

public sealed record InfrastructureSnapshot
{
    public DateTimeOffset CollectedAtUtc { get; init; } = DateTimeOffset.UtcNow;

    // Runtime & Server (.NET)
    public string FrameworkDescription { get; init; } = string.Empty;
    public string OsDescription { get; init; } = string.Empty;
    public string ProcessArchitecture { get; init; } = string.Empty;
    public string MachineName { get; init; } = string.Empty;
    public string EnvironmentName { get; init; } = string.Empty;
    public TimeSpan Uptime { get; init; }
    public int ProcessorCount { get; init; }
    public int ThreadCount { get; init; }

    // Memory & GC (bytes)
    public long WorkingSetBytes { get; init; }
    public long GcHeapBytes { get; init; }
    public long GcTotalAvailableMemoryBytes { get; init; }
    public int Gen0Collections { get; init; }
    public int Gen1Collections { get; init; }
    public int Gen2Collections { get; init; }

    // PostgreSQL
    public bool DatabaseHealthy { get; init; }
    public long DatabaseLatencyMs { get; init; }
    public string? DatabaseError { get; init; }
    public string DatabaseVersion { get; init; } = "-";
    public string DatabaseName { get; init; } = "-";
    public long DatabaseSizeBytes { get; init; }
    public int ActiveConnections { get; init; }
    public int MaxConnections { get; init; }
    public IReadOnlyList<DatabaseTableMetric> TopTables { get; init; } = [];
}
public sealed record DatabaseTableMetric(
    string TableName,
    long EstimatedRows,
    long TotalSizeBytes);