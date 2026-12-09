using Bplaboral.Domain.Companies;

namespace Bplaboral.UnitTests.Companies;

public sealed class CompanyTests
{
    [Fact]
    public void Company_requires_positive_tenant_and_admin_ids()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Company.Create(0, 1, "Empresa sintética"));
        Assert.Throws<ArgumentOutOfRangeException>(() => Company.Create(10, 0, "Empresa sintética"));
    }

    [Fact]
    public void Company_name_is_trimmed_and_bounded()
    {
        Company company = Company.Create(10, 20, "  Empresa sintética  ");

        Assert.Equal("Empresa sintética", company.Name);
        Assert.Throws<ArgumentException>(() => Company.Create(10, 20, new string('x', 201)));
    }

    [Fact]
    public void Default_matrices_are_empty_and_typed()
    {
        CompanyMatrix results = CompanyMatrix.CreateDefault(5, CompanyMatrixType.Results);
        CompanyMatrix hierarchy = CompanyMatrix.CreateDefault(5, CompanyMatrixType.Hierarchy);

        Assert.Equal("{}", results.PayloadJson);
        Assert.Equal(CompanyMatrixType.Results, results.MatrixType);
        Assert.Equal(CompanyMatrixType.Hierarchy, hierarchy.MatrixType);
    }
}