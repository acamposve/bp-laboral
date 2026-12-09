using Bplaboral.Domain.Departments;

namespace Bplaboral.UnitTests.Departments;

public sealed class LegacyDepartmentScopeParserTests
{
    [Fact]
    public void Comma_list_is_trimmed_deduplicated_and_invalid_tokens_are_quarantined()
    {
        LegacyDepartmentScope scope = LegacyDepartmentScopeParser.Parse(" 10, 20,10,abc,-1,0,30 ");

        Assert.Equal([10L, 20L, 30L], scope.ValidDepartmentIds);
        Assert.Equal(["abc", "-1", "0"], scope.QuarantinedTokens);
    }

    [Fact]
    public void Empty_value_has_no_grants_and_no_quarantine()
    {
        LegacyDepartmentScope scope = LegacyDepartmentScopeParser.Parse(" ");

        Assert.Empty(scope.ValidDepartmentIds);
        Assert.Empty(scope.QuarantinedTokens);
    }
}