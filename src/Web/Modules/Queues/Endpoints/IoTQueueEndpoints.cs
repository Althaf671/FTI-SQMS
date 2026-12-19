using System.Security.Cryptography;
using System.Text;
using FTI.SQMS.Web.Infrastructures.RateLimiting;
using FTI.SQMS.Web.Modules.Queues.Interfaces;
using FTI.SQMS.Web.Modules.Queues.Models;
using Microsoft.AspNetCore.Mvc;

namespace FTI.SQMS.Web.Modules.Queues.Endpoints;

internal static class IoTQueueEndpoints
{
    private const string ApiKeyHeaderName = "X-API-Key";
    private static readonly HttpClient TtsHttpClient = CreateTtsHttpClient();

    private static HttpClient CreateTtsHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0");
        return client;
    }

    public static IEndpointRouteBuilder MapIoTQueueEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var iotGroup = endpoints.MapGroup("/api/v1/iot")
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitingPolicies.MediumRateResource)
            .AddEndpointFilter(ValidateApiKeyAsync);

        iotGroup.MapPost("/tickets", async (
            [FromBody] IssueTicketRequest request,
            IQueueService queueService,
            CancellationToken cancellationToken) =>
        {
            var result = await queueService.IssueTicketAsync(request, cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/api/v1/iot/tickets/{result.Value!.TicketId}", result.Value)
                : Results.Problem(
                    title: result.Error.Code,
                    detail: result.Error.Description,
                    statusCode: StatusCodes.Status400BadRequest);
        });

        endpoints.MapGet("/api/v1/queues/display", async (
            IQueueService queueService,
            CancellationToken cancellationToken) =>
        {
            var result = await queueService.GetDisplayBoardAsync(cancellationToken);
            return Results.Ok(result.Value);
        })
        .AllowAnonymous()
        .RequireRateLimiting(RateLimitingPolicies.LowRateResource);

        endpoints.MapGet("/api/v1/queues/tickets/{ticketNumber}", async (
            string ticketNumber,
            IQueueService queueService,
            CancellationToken cancellationToken) =>
        {
            var normalized = (ticketNumber ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(normalized))
                return Results.BadRequest();

            var boardResult = await queueService.GetDisplayBoardAsync(cancellationToken);
            if (boardResult.IsFailure || boardResult.Value is null)
                return Results.NotFound();

            foreach (var dept in boardResult.Value.Departments)
            {
                if (dept.CurrentTicket is not null
                    && string.Equals(dept.CurrentTicket.TicketNumber, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    return Results.Ok(new
                    {
                        ticketNumber = dept.CurrentTicket.TicketNumber,
                        departmentCode = dept.DepartmentCode,
                        departmentName = dept.DepartmentName,
                        status = dept.CurrentTicket.Status.ToString()
                    });
                }

                var waiting = dept.WaitingList.FirstOrDefault(
                    w => string.Equals(w.TicketNumber, normalized, StringComparison.OrdinalIgnoreCase));
                if (waiting is not null)
                {
                    return Results.Ok(new
                    {
                        ticketNumber = waiting.TicketNumber,
                        departmentCode = dept.DepartmentCode,
                        departmentName = dept.DepartmentName,
                        status = "Waiting"
                    });
                }
            }

            return Results.NotFound(new { message = "Nomor antrean tidak ditemukan atau sudah selesai hari ini." });
        })
        .AllowAnonymous()
        .RequireRateLimiting(RateLimitingPolicies.LowRateResource);

        endpoints.MapGet("/api/v1/queues/tts", async (
            [FromQuery] string? text,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var trimmed = (text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(trimmed) || trimmed.Length > 200)
                return Results.BadRequest();

            try
            {
                var url = $"https://translate.google.com/translate_tts?ie=UTF-8&tl=id&client=tw-ob&q={Uri.EscapeDataString(trimmed)}";
                using var response = await TtsHttpClient.GetAsync(url, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    return Results.StatusCode(StatusCodes.Status502BadGateway);

                var audioBytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
                httpContext.Response.Headers.CacheControl = "public, max-age=3600";
                return Results.File(audioBytes, "audio/mpeg");
            }
            catch
            {
                return Results.StatusCode(StatusCodes.Status502BadGateway);
            }
        })
        .AllowAnonymous()
        .RequireRateLimiting(RateLimitingPolicies.MediumRateResource);

        return endpoints;
    }

    private static async ValueTask<object?> ValidateApiKeyAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var configuration = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var expectedKey = configuration["IoT:ApiKey"];

        if (string.IsNullOrWhiteSpace(expectedKey))
            return Results.Problem(
                title: "IoT.ApiKeyNotConfigured",
                detail: "Konfigurasi IoT:ApiKey belum diatur di server.",
                statusCode: StatusCodes.Status503ServiceUnavailable);

        if (!context.HttpContext.Request.Headers.TryGetValue(ApiKeyHeaderName, out var providedKey)
            || string.IsNullOrWhiteSpace(providedKey))
            return Results.Unauthorized();

        var expectedBytes = Encoding.UTF8.GetBytes(expectedKey);
        var providedBytes = Encoding.UTF8.GetBytes(providedKey.ToString());

        if (expectedBytes.Length != providedBytes.Length
            || !CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes))
            return Results.Unauthorized();

        return await next(context);
    }
}
