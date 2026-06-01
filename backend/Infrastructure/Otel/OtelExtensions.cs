using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Trace;

namespace CRM.Infrastructure.Otel;

public static class OtelExtensions
{
    /// <summary>
    /// Adds backend-specific OpenTelemetry instrumentation on top of Aspire ServiceDefaults.
    /// ServiceDefaults already handles: AspNetCore, HttpClient, Runtime instrumentation + UseOtlpExporter.
    /// </summary>
    public static IServiceCollection AddOpenTelemetryServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOpenTelemetry()
            .WithTracing(tracing => tracing
                .AddEntityFrameworkCoreInstrumentation());

        return services;
    }
}
