using System.Data.Common;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace FTI.SQMS.Web.Infrastructures.Observability;

internal sealed class QueryMetricsInterceptor(
    IQueryMetricsService queryMetrics,
    IHttpContextAccessor httpContextAccessor) : DbCommandInterceptor
{
    private string GetCaller()
    {
        var ctx = httpContextAccessor.HttpContext;
        if (ctx is null)
            return "Background";

        return $"{ctx.Request.Method} {ctx.Request.Path.Value ?? "/"}";
    }

    public override DbDataReader ReaderExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result)
    {
        queryMetrics.Record(command.CommandText, eventData.Duration.TotalMilliseconds, caller: GetCaller());
        return base.ReaderExecuted(command, eventData, result);
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        queryMetrics.Record(command.CommandText, eventData.Duration.TotalMilliseconds, caller: GetCaller());
        return base.ReaderExecutedAsync(command, eventData, result, cancellationToken);
    }

    public override int NonQueryExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        int result)
    {
        queryMetrics.Record(command.CommandText, eventData.Duration.TotalMilliseconds, caller: GetCaller());
        return base.NonQueryExecuted(command, eventData, result);
    }

    public override ValueTask<int> NonQueryExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        queryMetrics.Record(command.CommandText, eventData.Duration.TotalMilliseconds, caller: GetCaller());
        return base.NonQueryExecutedAsync(command, eventData, result, cancellationToken);
    }

    public override object? ScalarExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        object? result)
    {
        queryMetrics.Record(command.CommandText, eventData.Duration.TotalMilliseconds, caller: GetCaller());
        return base.ScalarExecuted(command, eventData, result);
    }

    public override ValueTask<object?> ScalarExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        object? result,
        CancellationToken cancellationToken = default)
    {
        queryMetrics.Record(command.CommandText, eventData.Duration.TotalMilliseconds, caller: GetCaller());
        return base.ScalarExecutedAsync(command, eventData, result, cancellationToken);
    }

    public override void CommandFailed(
        DbCommand command,
        CommandErrorEventData eventData)
    {
        queryMetrics.Record(
            command.CommandText,
            eventData.Duration.TotalMilliseconds,
            failed: true,
            errorMessage: eventData.Exception.Message,
            caller: GetCaller());

        base.CommandFailed(command, eventData);
    }

    public override Task CommandFailedAsync(
        DbCommand command,
        CommandErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        queryMetrics.Record(
            command.CommandText,
            eventData.Duration.TotalMilliseconds,
            failed: true,
            errorMessage: eventData.Exception.Message,
            caller: GetCaller());

        return base.CommandFailedAsync(command, eventData, cancellationToken);
    }
}
