using System.Diagnostics;
using FTI.SQMS.Web.SharedKernel.Interfaces;

namespace FTI.SQMS.Web.Infrastructures.Observability.OutgoingRequestObserver;

internal sealed class OutgoingRequestTrackingHandler : DelegatingHandler
{
    private readonly IOutgoingRequestTrackerService _tracker;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public OutgoingRequestTrackingHandler(
        IOutgoingRequestTrackerService tracker,
        IHttpContextAccessor httpContextAccessor)
    {
        _tracker = tracker;
        _httpContextAccessor = httpContextAccessor;
    }

    private string GetCaller()
    {
        var ctx = _httpContextAccessor.HttpContext;
        if (ctx is null)
            return "Background";

        return $"{ctx.Request.Method} {ctx.Request.Path.Value ?? "/"}";
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        var method = request.Method.Method;
        var host = request.RequestUri?.Host ?? "unknown";
        var path = request.RequestUri?.AbsolutePath ?? "/";
        var caller = GetCaller();

        try
        {
            var response = await base.SendAsync(request, cancellationToken);
            sw.Stop();

            var statusCode = (int)response.StatusCode;
            _tracker.Record(
                method: method,
                host: host,
                path: path,
                statusCode: statusCode,
                durationInMs: sw.Elapsed.TotalMilliseconds,
                isFailed: !response.IsSuccessStatusCode,
                errorMessage: response.IsSuccessStatusCode ? null : response.ReasonPhrase,
                caller: caller);

            return response;
        }
        catch (Exception ex)
        {
            sw.Stop();

            _tracker.Record(
                method: method,
                host: host,
                path: path,
                statusCode: null,
                durationInMs: sw.Elapsed.TotalMilliseconds,
                isFailed: true,
                errorMessage: ex.Message,
                caller: caller);

            throw;
        }
    }
}
