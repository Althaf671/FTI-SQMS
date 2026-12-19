

using System.Diagnostics;
using System.Text.Json;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FTI.SQMS.Web.Infrastructures.Outbox;

internal sealed class OutboxProcessorWorker : BackgroundService
{
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<OutboxProcessorWorker> _logger;
    private readonly OutboxOptions _options;
    private readonly IJobTrackerService _jobTracker;

    public OutboxProcessorWorker(
        IServiceScopeFactory serviceScopeFactory,
        ILogger<OutboxProcessorWorker> logger,
        IOptions<OutboxOptions> options,
        IJobTrackerService jobTracker)
    {
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
        _options = options.Value;
        _jobTracker = jobTracker;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_options.PollingIntervalSeconds));

        do
        {
            var sw = Stopwatch.StartNew();
            try
            {
                var processed = await ProcessBatchAsync(stoppingToken);
                sw.Stop();
                _jobTracker.Record(nameof(OutboxProcessorWorker), sw.Elapsed.TotalMilliseconds, processed);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                sw.Stop();
                _jobTracker.Record(nameof(OutboxProcessorWorker), sw.Elapsed.TotalMilliseconds, 0, isFailed: true, ex.Message);
                _logger.LogWarning(ex, "Outbox: batch gagal diproses.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task<int> ProcessBatchAsync(CancellationToken ct)
    {
        await using var scope = _serviceScopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

        await using var tx = await db.BeginTransactionAsync(ct);

        var messages = await db.OutboxMessages
            .FromSql($"""
                SELECT * FROM outbox_message
                WHERE processed_at IS NULL AND attempts < {_options.MaxAttempts}
                ORDER BY occurred_on
                LIMIT {_options.BatchSize}
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(ct);

        if (messages.Count == 0)
            return 0;

        foreach (var message in messages)
        {
            try
            {
                await DispatchAsync(scope.ServiceProvider, message, ct);
                message.ProcessedAt = DateTimeOffset.UtcNow;
                message.Error = null;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                message.Attempts++;
                message.Error = ex.Message.Length > 1000
                    ? ex.Message[..1000]
                    : ex.Message;

                _logger.LogWarning(
                    ex,
                    "Outbox {Id} gagal diproses (attempt {Attempts}).",
                    message.Id,
                    message.Attempts);
            }
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return messages.Count;
    }

    private static async Task DispatchAsync(
        IServiceProvider sp,
        OutboxMessage message,
        CancellationToken ct)
    {
        var eventType = Type.GetType(message.Type)
            ?? throw new InvalidOperationException($"Tipe event tidak ditemukan: {message.Type}");

        var domainEvent = JsonSerializer.Deserialize(message.Payload, eventType)
            ?? throw new InvalidOperationException("Payload outbox kosong.");

        var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(eventType);
        var handleMethod = handlerType.GetMethod("HandleAsync")
            ?? throw new InvalidOperationException($"Method HandleAsync tidak ditemukan pada {handlerType.Name}.");

        foreach (var handler in sp.GetServices(handlerType))
        {
            if (handler is null)
                continue;

            await (Task)handleMethod.Invoke(handler, [domainEvent, ct])!;
        }
    }
}
