

using FTI.SQMS.Web.Infrastructures.Observability.CacheObserver;
using FTI.SQMS.Web.Infrastructures.Observability.JobObserver;
using FTI.SQMS.Web.Infrastructures.Observability.OutgoingRequestObserver;
using FTI.SQMS.Web.SharedKernel.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace FTI.SQMS.Web.Infrastructures.Observability;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddObservability(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Options binding and validation
        services.AddOptions<TelemetryOptions>()
            .Bind(configuration.GetSection(TelemetryOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Options mapping
        services.AddOpenTelemetry();

        services.ConfigureOpenTelemetryTracerProvider((serviceProvider, tracing) =>
        {
            TelemetryOptions telemetry = serviceProvider
                .GetRequiredService<IOptions<TelemetryOptions>>()
                .Value;

            tracing.ConfigureResource(resource => resource.AddService(
                serviceName: telemetry.ServiceName,
                serviceVersion: telemetry.ServiceVersion));

            if (telemetry.EnableAspNetCoreInstrumentation)
                tracing.AddAspNetCoreInstrumentation();

            if (telemetry.EnableHttpClientInstrumentation)
                tracing.AddHttpClientInstrumentation();

            if (telemetry.EnableConsoleExporter)
                tracing.AddConsoleExporter();
        });

        services.AddScoped<IInfrastructureMetricsService, InfrastructureMetricsService>();
        services.AddSingleton<ITrafficMetricsService, TrafficMetricsService>();
        services.AddSingleton<IExceptionTrackerService, ExceptionTrackerService>();

        services.AddSingleton<IQueryMetricsService, QueryMetricService>();
        services.AddSingleton<QueryMetricsInterceptor>();

        services.AddSingleton<IOutgoingRequestTrackerService, OutgoingRequestTrackerService>();
        services.AddTransient<OutgoingRequestTrackingHandler>();
        services.ConfigureHttpClientDefaults(builder =>
            builder.AddHttpMessageHandler<OutgoingRequestTrackingHandler>());

        services.AddSingleton<IJobTrackerService, JobTrackerService>();

        services.AddSingleton<TrackedMemoryCache>();
        services.AddSingleton<IMemoryCache>(sp =>
            sp.GetRequiredService<TrackedMemoryCache>());
        services.AddSingleton<ICacheMetricsService>(sp =>
            sp.GetRequiredService<TrackedMemoryCache>());

        return services;
    }
}