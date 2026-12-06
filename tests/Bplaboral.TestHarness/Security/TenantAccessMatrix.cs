namespace Bplaboral.TestHarness.Security;

/// <summary>Cross-tenant operations that every slice must eventually exercise.</summary>
public enum TenantOperation
{
    Read,
    Create,
    Update,
    Delete,
    Export,
    Upload,
    Download,
    BackgroundJob
}

/// <summary>
/// One synthetic matrix row. D-06 and D-07 remain open, so this harness uses only synthetic
/// customer tenants and a caller-supplied policy; it does not encode a tenant or permission rule.
/// </summary>
public sealed record TenantAccessCase(
    string Name,
    TenantOperation Operation,
    string ActorTenant,
    string ResourceTenant,
    bool ExpectedAllowed);

/// <summary>Coverage skeleton for the security/tenancy test axis (T0-07).</summary>
public static class TenantAccessMatrix
{
    public const string ActorTenant = "SYNTH-TENANT-9001";
    public const string OtherTenant = "SYNTH-TENANT-9002";

    public static IReadOnlyList<TenantAccessCase> Cases { get; } =
    [
        new("read-own", TenantOperation.Read, ActorTenant, ActorTenant, true),
        new("create-own", TenantOperation.Create, ActorTenant, ActorTenant, true),
        new("update-own", TenantOperation.Update, ActorTenant, ActorTenant, true),
        new("delete-own", TenantOperation.Delete, ActorTenant, ActorTenant, true),
        new("export-own", TenantOperation.Export, ActorTenant, ActorTenant, true),
        new("upload-own", TenantOperation.Upload, ActorTenant, ActorTenant, true),
        new("download-own", TenantOperation.Download, ActorTenant, ActorTenant, true),
        new("background-own", TenantOperation.BackgroundJob, ActorTenant, ActorTenant, true),
        new("read-other", TenantOperation.Read, ActorTenant, OtherTenant, false),
        new("update-other", TenantOperation.Update, ActorTenant, OtherTenant, false),
        new("export-other", TenantOperation.Export, ActorTenant, OtherTenant, false),
        new("background-other", TenantOperation.BackgroundJob, ActorTenant, OtherTenant, false)
    ];
}