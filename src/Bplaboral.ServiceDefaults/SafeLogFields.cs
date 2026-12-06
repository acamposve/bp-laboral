namespace Bplaboral.ServiceDefaults;

/// <summary>
/// Allow-listed structured fields for one logical operation. Only these properties can
/// enter the log payload; arbitrary scopes, DTOs, and request data are not serialized.
/// </summary>
public sealed class SafeLogFields
{
    public string? Operation { get; set; }

    public string? Outcome { get; set; }

    public double? DurationMs { get; set; }

    public int? Count { get; set; }

    public string? ErrorCode { get; set; }

    public string? Dependency { get; set; }
}