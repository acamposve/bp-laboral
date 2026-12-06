using System.Reflection;

using Bplaboral.Domain;

namespace Bplaboral.UnitTests;

public sealed class ArchitectureTests
{
    [Fact]
    public void Domain_DoesNotReferenceWebDataOrOrchestrationFrameworks()
    {
        string[] referencedAssemblies = typeof(DomainAssemblyMarker)
            .Assembly
            .GetReferencedAssemblies()
            .Select(assembly => assembly.Name ?? string.Empty)
            .ToArray();

        Assert.DoesNotContain(referencedAssemblies, name =>
            name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedAssemblies, name =>
            name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedAssemblies, name =>
            name.StartsWith("Npgsql", StringComparison.Ordinal));
        Assert.DoesNotContain(referencedAssemblies, name =>
            name.StartsWith("Aspire", StringComparison.Ordinal));
    }

    [Fact]
    public void Application_ReferencesDomain()
    {
        Assembly application = typeof(Bplaboral.Application.ApplicationAssemblyMarker).Assembly;

        Assert.Contains(
            application.GetReferencedAssemblies(),
            assembly => string.Equals(assembly.Name, "Bplaboral.Domain", StringComparison.Ordinal));
    }
}