namespace Bplaboral.ServiceDefaults;

/// <summary>
/// Holds the current opaque correlation ID for the active async request flow.
/// </summary>
public static class CorrelationContext
{
    private static readonly AsyncLocal<string?> CurrentValue = new();

    /// <summary>Gets or sets the current correlation ID; never a user identifier.</summary>
    public static string? Current
    {
        get => CurrentValue.Value;
        internal set => CurrentValue.Value = value;
    }
}