using Bplaboral.Infrastructure;

namespace Bplaboral.IntegrationTests;

public sealed class InfrastructureSmokeTests
{
    [Fact]
    public void InfrastructureAssembly_IsLoadable()
    {
        string? name = typeof(InfrastructureAssemblyMarker).Assembly.GetName().Name;

        Assert.Equal("Bplaboral.Infrastructure", name);
    }
}