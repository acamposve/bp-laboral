using System.Diagnostics;
using System.Reflection;

using Bplaboral.ServiceDefaults;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.ServiceDiscovery;

using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Microsoft.Extensions.Hosting;

/// <summary>
/// Shared Aspire defaults: service discovery, resilience, health checks,
/// PII-safe logging, correlation IDs, and conditional OpenTelemetry export.
/// </summary>
public static class Extensions
{
    private const string HealthEndpointPath = "/health";
    private const string AlivenessEndpointPath = "/alive";

    public static TBuilder AddServiceDefaults<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        builder.ConfigureOpenTelemetry();
        builder.AddDefaultHealthChecks();
        builder.ConfigurePiiSafeLogging();

        builder.Services.AddServiceDiscovery();
        builder.Services.ConfigureHttpClientDefaults(http =>
        {
            http.AddStandardResilienceHandler();
            http.AddServiceDiscovery();
        });

        return builder;
    }

    public static TBuilder ConfigureOpenTelemetry<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics =>
            {
                metrics.AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation();
            })
            .WithTracing(tracing =>
            {
                tracing.AddSource(builder.Environment.ApplicationName)
                    .AddAspNetCoreInstrumentation(instrumentation =>
                        instrumentation.Filter = context =>
                            !context.Request.Path.StartsWithSegments(HealthEndpointPath, StringComparison.OrdinalIgnoreCase)
                            && !context.Request.Path.StartsWithSegments(AlivenessEndpointPath, StringComparison.OrdinalIgnoreCase))
                    .AddHttpClientInstrumentation();
            });

        AddOpenTelemetryExporter(builder);
        return builder;
    }

    public static TBuilder AddDefaultHealthChecks<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        builder.Services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), [HealthCheckDefaults.Liveness])
            // Readiness dependency that needs no infrastructure reference: the key ring is a
            // framework concern, so it belongs in the shared defaults (T0-05b). Database
            // readiness is registered by the composition root that owns the DbContext.
            .AddCheck<DataProtectionReadinessCheck>(
                "data-protection",
                failureStatus: null,
                tags: [HealthCheckDefaults.Readiness],
                timeout: HealthCheckDefaults.CheckTimeout);

        return builder;
    }

    public static WebApplication MapDefaultEndpoints(this WebApplication app)
    {
        app.MapGet(AlivenessEndpointPath, (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Json(new { status = "alive" });
        }).AllowAnonymous().ExcludeFromDescription();

        bool exposeReadiness = app.Environment.IsDevelopment()
            || app.Configuration.GetValue("Health:ExposeReadiness", false);
        if (exposeReadiness)
        {
            app.MapHealthChecks(HealthEndpointPath, new HealthCheckOptions
            {
                // Every registered check runs: a new dependency cannot be left out of readiness
                // by forgetting a tag. Only "Healthy" means ready; a degraded host must not take
                // traffic either, so both degraded and unhealthy answers are 503.
                ResponseWriter = WriteReadinessAsync,
                ResultStatusCodes = new Dictionary<HealthStatus, int>
                {
                    [HealthStatus.Healthy] = StatusCodes.Status200OK,
                    [HealthStatus.Degraded] = StatusCodes.Status503ServiceUnavailable,
                    [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
                }
            }).AllowAnonymous();
        }

        return app;
    }

    private static Task WriteReadinessAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        context.Response.Headers.CacheControl = "no-store";
        string status = report.Status == HealthStatus.Healthy ? "ready" : "not_ready";
        return context.Response.WriteAsJsonAsync(new { status });
    }

    private static void ConfigurePiiSafeLogging<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        builder.Logging.ClearProviders();
        LogLevel minimumLevel = Enum.TryParse(
            builder.Configuration["Logging:LogLevel:Default"],
            ignoreCase: true,
            out LogLevel parsed)
            ? parsed
            : LogLevel.Information;

        builder.Logging.AddProvider(new RedactingConsoleLoggerProvider(
            minimumLevel: minimumLevel,
            serviceName: builder.Environment.ApplicationName,
            serviceVersion: Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "unknown",
            environment: builder.Environment.EnvironmentName));
    }

    private static void AddOpenTelemetryExporter<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        string? endpoint = builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]
            ?? builder.Configuration["Telemetry:OtlpEndpoint"];

        if (!string.IsNullOrWhiteSpace(endpoint))
        {
            builder.Services.AddOpenTelemetry().UseOtlpExporter();
        }
    }
}