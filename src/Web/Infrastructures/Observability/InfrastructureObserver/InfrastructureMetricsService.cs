using System.Data;
using System.Diagnostics;
using System.Runtime.InteropServices;
using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.Infrastructures.Observability;

internal sealed class InfrastructureMetricsService : IInfrastructureMetricsService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IHostEnvironment _hostEnvironment;
    private readonly ILogger<InfrastructureMetricsService> _logger;

    private static readonly DateTime ProcessStartUtc = Process.GetCurrentProcess().StartTime.ToUniversalTime();

    public InfrastructureMetricsService(
        IApplicationDbContext dbContext,
        IHostEnvironment hostEnvironment,
        ILogger<InfrastructureMetricsService> logger)
    {
        _dbContext = dbContext;
        _hostEnvironment = hostEnvironment;
        _logger = logger;
    }

    public async Task<InfrastructureSnapshot> GetSnapshotAsync(
        CancellationToken cancellationToken)
    {
        using var process = Process.GetCurrentProcess();
        var gcInfo = GC.GetGCMemoryInfo();
        var dbHealthy = false;
        long dbLatencyMs = 0;
        string? dbError = null;
        var dbVersion = "-";
        var dbName = "-";
        long dbSizeBytes = 0;
        var activeConnections = 0;
        var maxConnections = 0;
        var topTables = new List<DatabaseTableMetric>();
        var sw = Stopwatch.StartNew();
        try
        {
            var conn = _dbContext.GetDbConnection();
            var shouldClose = conn.State != ConnectionState.Open;
            if (shouldClose)
            {
                await conn.OpenAsync(cancellationToken);
            }
            try
            {
                await using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = """
                        SELECT
                            current_setting('server_version') AS version,
                            current_database() AS db_name,
                            pg_database_size(current_database()) AS db_size,
                            (SELECT count(*)::int FROM pg_stat_activity WHERE datname = current_database()) AS active_conns,
                            current_setting('max_connections')::int AS max_conns;
                        """;
                    await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
                    if (await reader.ReadAsync(cancellationToken))
                    {
                        dbVersion = reader.GetString(0);
                        dbName = reader.GetString(1);
                        dbSizeBytes = reader.GetInt64(2);
                        activeConnections = reader.GetInt32(3);
                        maxConnections = reader.GetInt32(4);
                    }
                }

                await using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = """
                        SELECT
                            relname AS table_name,
                            GREATEST(n_live_tup, 0)::bigint AS est_rows,
                            pg_total_relation_size(relid)::bigint AS total_size
                        FROM pg_stat_user_tables
                        ORDER BY pg_total_relation_size(relid) DESC
                        LIMIT 8;
                        """;
                    await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
                    while (await reader.ReadAsync(cancellationToken))
                    {
                        topTables.Add(new DatabaseTableMetric(
                            TableName: reader.GetString(0),
                            EstimatedRows: reader.GetInt64(1),
                            TotalSizeBytes: reader.GetInt64(2)));
                    }
                }
                dbHealthy = true;
            }
            finally
            {
                if (shouldClose)
                {
                    await conn.CloseAsync();
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gagal mengambil metrik infrastruktur PostgreSQL.");
            dbError = ex.Message;
        }
        finally
        {
            sw.Stop();
            dbLatencyMs = sw.ElapsedMilliseconds;
        }

        return new InfrastructureSnapshot
        {
            CollectedAtUtc = DateTimeOffset.UtcNow,
            FrameworkDescription = RuntimeInformation.FrameworkDescription,
            OsDescription = RuntimeInformation.OSDescription,
            ProcessArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
            MachineName = Environment.MachineName,
            EnvironmentName = _hostEnvironment.EnvironmentName,
            Uptime = DateTime.UtcNow - ProcessStartUtc,
            ProcessorCount = Environment.ProcessorCount,
            ThreadCount = process.Threads.Count,
            WorkingSetBytes = process.WorkingSet64,
            GcHeapBytes = GC.GetTotalMemory(forceFullCollection: false),
            GcTotalAvailableMemoryBytes = gcInfo.TotalAvailableMemoryBytes,
            Gen0Collections = GC.CollectionCount(0),
            Gen1Collections = GC.CollectionCount(1),
            Gen2Collections = GC.CollectionCount(2),
            DatabaseHealthy = dbHealthy,
            DatabaseLatencyMs = dbLatencyMs,
            DatabaseError = dbError,
            DatabaseVersion = dbVersion,
            DatabaseName = dbName,
            DatabaseSizeBytes = dbSizeBytes,
            ActiveConnections = activeConnections,
            MaxConnections = maxConnections,
            TopTables = topTables
        };
    }
}