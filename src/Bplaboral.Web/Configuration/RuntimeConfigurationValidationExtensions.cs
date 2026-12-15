using Microsoft.Extensions.Options;

namespace Bplaboral.Web.Configuration;

/// <summary>
/// Fail-closed startup validation for the deployment configuration categories in
/// <c>docs/migration/ENVIRONMENT_MATRIX.md</c> §3/§4 (T0-11b).
/// </summary>
/// <remarks>
/// Local/Development remains runnable without a database or persistent key ring so the
/// scaffold and web tests can run. Staging/Production require the externally supplied
/// prerequisites and reject unsafe defaults. Error messages are constant codes: no
/// connection string, path, endpoint, key, or other value is included.
/// </remarks>
public static class RuntimeConfigurationValidationExtensions
{
    public const string ConnectionStringMissing = "CONFIG_DATABASE_MISSING";
    public const string DataProtectionMissing = "CONFIG_DATA_PROTECTION_MISSING";
    public const string DataProtectionPathNotAbsolute = "CONFIG_DATA_PROTECTION_PATH_NOT_ABSOLUTE";
    public const string DataProtectionKeyRingUnavailable = "CONFIG_DATA_PROTECTION_KEYRING_UNAVAILABLE";
    public const string StorageRootMissing = "CONFIG_STORAGE_ROOT_MISSING";
    public const string StorageRootNotAbsolute = "CONFIG_STORAGE_ROOT_NOT_ABSOLUTE";
    public const string AuditSinkMissing = "CONFIG_AUDIT_SINK_MISSING";
    public const string TelemetryMissing = "CONFIG_TELEMETRY_ENDPOINT_MISSING";
    public const string HttpsRequired = "CONFIG_HTTPS_REQUIRED";
    public const string CookieSecurePolicyRequired = "CONFIG_COOKIE_SECURE_REQUIRED";
    public const string FeatureFlagEnabled = "CONFIG_FEATURE_FLAG_ENABLED";

    public static IServiceCollection AddBplaboralRuntimeValidation(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        bool isDeployed = !environment.IsDevelopment()
            && !string.Equals(environment.EnvironmentName, "CI", StringComparison.OrdinalIgnoreCase);

        services.AddOptions<RuntimeConfigurationOptions>()
            .Configure(options =>
            {
                options.ConnectionString = configuration.GetConnectionString("Default");
                options.DataProtectionKeyRingPath = configuration["DataProtection:KeyRingPath"];
                options.StorageDocumentsRoot = configuration["Storage:Documents:Root"];
                options.AuditSink = configuration["Audit:Sink"];
                options.TelemetryOtlpEndpoint = configuration["Telemetry:OtlpEndpoint"]
                    ?? configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];
                options.CookieSecurePolicy = configuration["Authentication:Cookie:SecurePolicy"];
                options.RequireHttps = configuration.GetValue("Security:RequireHttps", isDeployed);
                options.EnabledFeatureFlags = configuration.GetSection("Features")
                    .GetChildren()
                    .Where(child => bool.TryParse(child.Value, out bool enabled) && enabled)
                    .Select(child => child.Key)
                    .ToArray();
            })
            .Validate(
                options => !isDeployed || !string.IsNullOrWhiteSpace(options.ConnectionString),
                ConnectionStringMissing)
            .Validate(
                options => !isDeployed || !string.IsNullOrWhiteSpace(options.DataProtectionKeyRingPath),
                DataProtectionMissing)
            .Validate(
                options => !isDeployed || string.IsNullOrWhiteSpace(options.DataProtectionKeyRingPath)
                    || Path.IsPathRooted(options.DataProtectionKeyRingPath),
                DataProtectionPathNotAbsolute)
            // Without an existing, writable key ring the host can still answer /alive and serve
            // static files, but the first cookie or antiforgery operation (e.g. POST sign-in)
            // fails with a generic 500. Reject it at startup with a constant code instead.
            .Validate(
                options => !isDeployed
                    || string.IsNullOrWhiteSpace(options.DataProtectionKeyRingPath)
                    || !Path.IsPathRooted(options.DataProtectionKeyRingPath)
                    || Directory.Exists(options.DataProtectionKeyRingPath),
                DataProtectionKeyRingUnavailable)
            .Validate(
                options => !isDeployed
                    || string.IsNullOrWhiteSpace(options.DataProtectionKeyRingPath)
                    || !Path.IsPathRooted(options.DataProtectionKeyRingPath)
                    || !Directory.Exists(options.DataProtectionKeyRingPath)
                    || IsDirectoryWritable(options.DataProtectionKeyRingPath),
                DataProtectionKeyRingUnavailable)
            .Validate(
                options => !isDeployed || !string.IsNullOrWhiteSpace(options.StorageDocumentsRoot),
                StorageRootMissing)
            .Validate(
                options => !isDeployed || string.IsNullOrWhiteSpace(options.StorageDocumentsRoot)
                    || Path.IsPathRooted(options.StorageDocumentsRoot),
                StorageRootNotAbsolute)
            .Validate(
                options => !isDeployed || !string.IsNullOrWhiteSpace(options.AuditSink),
                AuditSinkMissing)
            .Validate(
                options => !isDeployed || !string.IsNullOrWhiteSpace(options.TelemetryOtlpEndpoint),
                TelemetryMissing)
            .Validate(
                options => !isDeployed || options.RequireHttps,
                HttpsRequired)
            .Validate(
                options => !isDeployed
                    || string.Equals(options.CookieSecurePolicy, "Always", StringComparison.OrdinalIgnoreCase),
                CookieSecurePolicyRequired)
            .Validate(
                options => !isDeployed || options.EnabledFeatureFlags.Count == 0,
                FeatureFlagEnabled)
            .ValidateOnStart();

        return services;
    }

    private static bool IsDirectoryWritable(string directoryPath)
    {
        try
        {
            string probePath = Path.Combine(directoryPath, $".probe-{Guid.NewGuid():N}");
            using (File.Create(probePath))
            {
            }
            File.Delete(probePath);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}