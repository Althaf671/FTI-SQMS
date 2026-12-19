using System.Text.RegularExpressions;
using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.Infrastructures.Observability;

internal sealed partial class QueryMetricService : IQueryMetricsService
{
    private const double SlowQueryThresholdMs = 100.0;
    private const int MaxCommandTextLength = 2000;
    private const int BufferSize = 100;

    private static readonly string[] AuthTableTokens =
        ["asp_net_", "aspnet", "user_session", "role_permission", "user_claims", "user_tokens", "user_logins"];

    private readonly RingBuffer<QueryMetricEntry> _writeQueries = new(BufferSize);
    private readonly RingBuffer<QueryMetricEntry> _recentQueries = new(BufferSize);
    private readonly RingBuffer<QueryMetricEntry> _authQueries = new(BufferSize);
    private readonly RingBuffer<QueryMetricEntry> _outboxQueries = new(BufferSize);
    private readonly RingBuffer<QueryMetricEntry> _slowOrFailedQueries = new(BufferSize);
    private readonly DateTimeOffset _startedAtUtc = DateTimeOffset.UtcNow;

    private long _totalQueries;
    private long _slowQueryCount;
    private long _failedQueryCount;
    private long _totalDurationTicks;

    public void Record(
        string commandText,
        double durationInMs,
        bool failed = false,
        string? errorMessage = null,
        string? caller = null)
    {
        var normalizedSql = string.IsNullOrWhiteSpace(commandText)
            ? "(empty)"
            : commandText.Trim();

        var (commandType, primaryStatement) = DetectPrimaryStatement(normalizedSql);
        var targetTable = ExtractTableName(primaryStatement);

        if (normalizedSql.Length > MaxCommandTextLength)
        {
            normalizedSql = normalizedSql[..MaxCommandTextLength] + "\n... (dipotong)";
        }

        var isSlow = durationInMs >= SlowQueryThresholdMs;

        var entry = new QueryMetricEntry
        {
            TimestampUtc = DateTimeOffset.UtcNow,
            CommandType = commandType,
            TargetTable = targetTable,
            Caller = caller,
            CommandText = normalizedSql,
            DurationMs = Math.Round(durationInMs, 2),
            IsSlow = isSlow,
            IsFailed = failed,
            ErrorMessage = errorMessage
        };

        if (IsPureOutboxQuery(normalizedSql, commandType))
        {
            _outboxQueries.Add(entry);
        }
        else if (IsAuthQuery(normalizedSql))
        {
            _authQueries.Add(entry);
        }
        else if (commandType is "INSERT" or "UPDATE" or "DELETE")
        {
            _writeQueries.Add(entry);
        }
        else
        {
            _recentQueries.Add(entry);
        }

        if (isSlow || failed)
        {
            _slowOrFailedQueries.Add(entry);
        }

        Interlocked.Increment(ref _totalQueries);
        Interlocked.Add(ref _totalDurationTicks, (long)Math.Round(durationInMs * 10));

        if (isSlow)
            Interlocked.Increment(ref _slowQueryCount);

        if (failed)
            Interlocked.Increment(ref _failedQueryCount);
    }

    public QuerySnapshot GetSnapshot()
    {
        var total = Interlocked.Read(ref _totalQueries);
        var slow = Interlocked.Read(ref _slowQueryCount);
        var failed = Interlocked.Read(ref _failedQueryCount);
        var totalTenthsMs = Interlocked.Read(ref _totalDurationTicks);

        var writes = _writeQueries.GetSnapshot();
        var reads = _recentQueries.GetSnapshot();
        var auth = _authQueries.GetSnapshot();
        var outbox = _outboxQueries.GetSnapshot();
        var slowOrFailed = _slowOrFailedQueries.GetSnapshot();

        var slowest = slowOrFailed
            .Concat(writes)
            .Concat(reads)
            .Concat(auth)
            .DistinctBy(q => q.Id)
            .OrderByDescending(q => q.DurationMs)
            .Take(10)
            .ToArray();

        var avgDuration = total > 0 ? Math.Round(totalTenthsMs / 10.0 / total, 2) : 0;

        return new QuerySnapshot
        {
            CollectedAtUtc = DateTimeOffset.UtcNow,
            StartedAtUtc = _startedAtUtc,
            TotalQueries = total,
            SlowQueryCount = slow,
            FailedQueryCount = failed,
            AverageDurationMs = avgDuration,
            SlowThresholdMs = SlowQueryThresholdMs,
            BufferCount = reads.Count,
            BufferCapacity = _recentQueries.Capacity,
            WriteBufferCapacity = _writeQueries.Capacity,
            AuthBufferCapacity = _authQueries.Capacity,
            OutboxBufferCapacity = _outboxQueries.Capacity,
            SlowestQueries = slowest,
            WriteQueries = writes,
            RecentQueries = reads,
            AuthQueries = auth,
            OutboxQueries = outbox
        };
    }

    private static bool IsPureOutboxQuery(string sql, string commandType)
    {
        if (!sql.Contains("outbox", StringComparison.OrdinalIgnoreCase))
            return false;

        if (commandType is "UPDATE" or "DELETE" && sql.Contains(';'))
            return false;

        return true;
    }

    private static bool IsAuthQuery(string sql)
    {
        foreach (var token in AuthTableTokens)
        {
            if (sql.Contains(token, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private static (string CommandType, string PrimaryStatement) DetectPrimaryStatement(string sql)
    {
        var statements = sql.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string? fallbackType = null;
        string? fallbackStmt = null;

        foreach (var stmt in statements)
        {
            var type = DetectSingleStatementType(stmt);
            fallbackType ??= type;
            fallbackStmt ??= stmt;

            var isMetaInsert = type == "INSERT" &&
                (stmt.Contains("audit_log", StringComparison.OrdinalIgnoreCase) ||
                 stmt.Contains("outbox", StringComparison.OrdinalIgnoreCase));

            if (!isMetaInsert)
                return (type, stmt);
        }

        return (fallbackType ?? "OTHER", fallbackStmt ?? sql);
    }

    private static string DetectSingleStatementType(string sql)
    {
        var span = sql.AsSpan().TrimStart();
        while (span.StartsWith("--"))
        {
            var nl = span.IndexOf('\n');
            if (nl < 0) break;
            span = span[(nl + 1)..].TrimStart();
        }

        if (span.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase) ||
            span.StartsWith("WITH", StringComparison.OrdinalIgnoreCase))
            return "SELECT";

        if (span.StartsWith("INSERT", StringComparison.OrdinalIgnoreCase))
            return "INSERT";

        if (span.StartsWith("UPDATE", StringComparison.OrdinalIgnoreCase))
            return "UPDATE";

        if (span.StartsWith("DELETE", StringComparison.OrdinalIgnoreCase))
            return "DELETE";

        return "OTHER";
    }

    private static string? ExtractTableName(string sql)
    {
        var match = TableNameRegex().Match(sql);
        return match.Success ? match.Groups[1].Value.Trim('"') : null;
    }

    [GeneratedRegex(@"\b(?:FROM|INTO|UPDATE)\s+""?([a-zA-Z0-9_]+)""?", RegexOptions.IgnoreCase)]
    private static partial Regex TableNameRegex();
}
