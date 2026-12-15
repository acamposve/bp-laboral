using System.Net;

using Bplaboral.Web.Configuration;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace Bplaboral.WebTests;

public sealed class StartupConfigurationValidationTests
{
    private const string SyntheticDatabase =
        "Host=127.0.0.1;Port=5432;Database=bplaboral_validation;Username=validation";

    [Theory]
    [InlineData("ConnectionStrings:Default", RuntimeConfigurationValidationExtensions.ConnectionStringMissing)]
    [InlineData("DataProtection:KeyRingPath", RuntimeConfigurationValidationExtensions.DataProtectionMissing)]
    [InlineData("Storage:Documents:Root", RuntimeConfigurationValidationExtensions.StorageRootMissing)]
    [InlineData("Audit:Sink", RuntimeConfigurationValidationExtensions.AuditSinkMissing)]
    [InlineData("Telemetry:OtlpEndpoint", RuntimeConfigurationValidationExtensions.TelemetryMissing)]
    public void Production_MissingRequiredSetting_FailsStartup(
        string missingKey,
        string expectedCode)
    {
        Dictionary<string, string?> values = CompleteProductionConfiguration();
        values.Remove(missingKey);

        Exception failure = CaptureStartupFailure(values);

        Assert.Contains(expectedCode, failure.ToString(), StringComparison.Ordinal);
        AssertSafeFailure(failure);
    }

    [Fact]
    public void Production_MissingKeyRingDirectory_FailsStartupWithConstantCode()
    {
        Dictionary<string, string?> values = CompleteProductionConfiguration();
        values["DataProtection:KeyRingPath"] = Path.Combine(
            Path.GetTempPath(),
            $"bplaboral-missing-keys-{Guid.NewGuid():N}");

        Exception failure = CaptureStartupFailure(values);

        Assert.Contains(
            RuntimeConfigurationValidationExtensions.DataProtectionKeyRingUnavailable,
            failure.ToString(),
            StringComparison.Ordinal);
        AssertSafeFailure(failure);
    }

    [Theory]
    [InlineData("Security:RequireHttps", "false", RuntimeConfigurationValidationExtensions.HttpsRequired)]
    [InlineData("Authentication:Cookie:SecurePolicy", "SameAsRequest", RuntimeConfigurationValidationExtensions.CookieSecurePolicyRequired)]
    [InlineData("Features:LegacyPasswordBridge", "true", RuntimeConfigurationValidationExtensions.FeatureFlagEnabled)]
    public void Production_UnsafeSetting_FailsStartup(
        string key,
        string value,
        string expectedCode)
    {
        Dictionary<string, string?> values = CompleteProductionConfiguration();
        values[key] = value;

        Exception failure = CaptureStartupFailure(values);

        Assert.Contains(expectedCode, failure.ToString(), StringComparison.Ordinal);
        AssertSafeFailure(failure);
    }

    [Fact]
    public async Task LocalDevelopment_WithCompleteDefaults_Starts()
    {
        using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Development"));
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/alive");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static WebApplicationFactory<Program> CreateProductionFactory(Dictionary<string, string?> values)
    {
        return new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Production");
                builder.ConfigureAppConfiguration((_, configuration) =>
                    configuration.AddInMemoryCollection(values));
            });
    }

    private static Exception CaptureStartupFailure(Dictionary<string, string?> values)
    {
        using WebApplicationFactory<Program> factory = CreateProductionFactory(values);
        Exception? failure = Record.Exception(() => factory.CreateClient());
        Assert.NotNull(failure);
        return failure;
    }

    private static void AssertSafeFailure(Exception failure)
    {
        string message = failure.ToString();
        Assert.DoesNotContain(SyntheticDatabase, message, StringComparison.Ordinal);
        Assert.DoesNotContain("bplaboral-validation-keys", message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("bplaboral-validation-docs", message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("synthetic://audit", message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("127.0.0.1", message, StringComparison.Ordinal);
    }

    private static Dictionary<string, string?> CompleteProductionConfiguration()
    {
        // The deployed validation now requires an existing, writable key ring directory, so the
        // baseline configuration must satisfy that prerequisite for unrelated cases to fail for
        // the setting under test rather than for a missing directory.
        string keyRingPath = Path.Combine(Path.GetTempPath(), "bplaboral-validation-keys");
        string documentsRoot = Path.Combine(Path.GetTempPath(), "bplaboral-validation-docs");
        Directory.CreateDirectory(keyRingPath);
        Directory.CreateDirectory(documentsRoot);

        return new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["ConnectionStrings:Default"] = SyntheticDatabase,
            ["DataProtection:KeyRingPath"] = keyRingPath,
            ["Storage:Documents:Root"] = documentsRoot,
            ["Audit:Sink"] = "synthetic://audit",
            ["Telemetry:OtlpEndpoint"] = "http://127.0.0.1:4317",
            ["Authentication:Cookie:SecurePolicy"] = "Always",
            ["Security:RequireHttps"] = "true"
        };
    }
}