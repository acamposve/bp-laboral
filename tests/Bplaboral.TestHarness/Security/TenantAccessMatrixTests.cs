using Bplaboral.TestHarness.Security;

namespace Bplaboral.TestHarness.SecurityTests;

public sealed class TenantAccessMatrixTests
{
    [Fact]
    public void Matrix_CoversEveryRequiredOperation()
    {
        TenantOperation[] required = Enum.GetValues<TenantOperation>();

        Assert.All(required, operation =>
            Assert.Contains(TenantAccessMatrix.Cases, testCase => testCase.Operation == operation));
    }

    [Fact]
    public void Matrix_UsesSyntheticTenantIdentifiersOnly()
    {
        Assert.All(TenantAccessMatrix.Cases, testCase =>
        {
            Assert.StartsWith("SYNTH-TENANT-", testCase.ActorTenant, StringComparison.Ordinal);
            Assert.StartsWith("SYNTH-TENANT-", testCase.ResourceTenant, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void CrossTenantCases_AreDeniedBySyntheticBaselinePolicy()
    {
        var crossTenant = TenantAccessMatrix.Cases
            .Where(testCase => !string.Equals(testCase.ActorTenant, testCase.ResourceTenant, StringComparison.Ordinal))
            .ToArray();

        Assert.NotEmpty(crossTenant);
        Assert.All(crossTenant, testCase => Assert.False(BaselinePolicy.Allows(testCase)));
    }

    [Fact]
    public void OwnTenantCases_AreAllowedBySyntheticBaselinePolicy()
    {
        var ownTenant = TenantAccessMatrix.Cases
            .Where(testCase => string.Equals(testCase.ActorTenant, testCase.ResourceTenant, StringComparison.Ordinal))
            .ToArray();

        Assert.NotEmpty(ownTenant);
        Assert.All(ownTenant, testCase => Assert.True(BaselinePolicy.Allows(testCase)));
    }

    /// <summary>
    /// Deliberately synthetic, non-production policy used only to prove the matrix can express
    /// allow/deny. The real tenant policy is blocked by D-06/D-07 and is not implemented here.
    /// </summary>
    private static class BaselinePolicy
    {
        public static bool Allows(TenantAccessCase testCase)
        {
            return string.Equals(testCase.ActorTenant, testCase.ResourceTenant, StringComparison.Ordinal);
        }
    }
}