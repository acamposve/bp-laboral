using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Bplaboral.ServiceDefaults;

/// <summary>
/// Readiness check for the data-protection key ring (T0-05b).
/// </summary>
/// <remarks>
/// <para>
/// Authentication cookies, antiforgery tokens, and any other protected payload cannot be produced
/// without a usable key ring, so a host that answers traffic while unable to protect data is not
/// ready. The check performs a real protect/unprotect round trip through the configured
/// <see cref="IDataProtectionProvider"/> instead of inspecting configuration: an unreadable or
/// unwritable key store fails the round trip, which is exactly the condition readiness must
/// report. The provider creates a key on first use, which is its own documented behaviour.
/// </para>
/// <para>
/// The check is deliberately uninformative on failure: it returns a constant description and does
/// not attach the caught exception, so key paths, key material, and storage detail never reach the
/// response body or the log.
/// </para>
/// </remarks>
public sealed class DataProtectionReadinessCheck : IHealthCheck
{
    private const string ProbePurpose = "bplaboral.readiness.probe";
    private const string ProbePayload = "readiness";
    private const string UnavailableDescription = "data_protection_unavailable";

    private readonly IDataProtectionProvider provider;

    /// <summary>Creates the check over the host's configured data-protection provider.</summary>
    /// <param name="provider">Provider resolved from the host's service collection.</param>
    public DataProtectionReadinessCheck(IDataProtectionProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        this.provider = provider;
    }

    /// <inheritdoc />
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            IDataProtector protector = this.provider.CreateProtector(ProbePurpose);
            string protectedPayload = protector.Protect(ProbePayload);
            string roundTripped = protector.Unprotect(protectedPayload);

            return Task.FromResult(
                string.Equals(roundTripped, ProbePayload, StringComparison.Ordinal)
                    ? HealthCheckResult.Healthy()
                    : HealthCheckResult.Unhealthy(UnavailableDescription));
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // Any key-store failure (unreadable, unwritable, corrupt key) means the host cannot
            // protect data. The exception is intentionally not attached: see the type remarks.
            return Task.FromResult(HealthCheckResult.Unhealthy(UnavailableDescription));
        }
    }
}