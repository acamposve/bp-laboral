using Bplaboral.Domain;

namespace Bplaboral.Application;

/// <summary>
/// Marker type used by architecture tests to identify the application assembly.
/// </summary>
public sealed class ApplicationAssemblyMarker
{
    /// <summary>
    /// Gets the domain marker type, which keeps the application-to-domain
    /// assembly reference explicit for architecture verification.
    /// </summary>
    public static Type DomainMarkerType => typeof(DomainAssemblyMarker);
}