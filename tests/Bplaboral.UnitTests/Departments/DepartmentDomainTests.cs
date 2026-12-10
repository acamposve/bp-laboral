using Bplaboral.Domain.Departments;

namespace Bplaboral.UnitTests.Departments;

/// <summary>T2-01: department category invariants and name normalization.</summary>
public sealed class DepartmentDomainTests
{
    [Fact]
    public void Create_rejects_invalid_category()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Department.Create(10, "Ventas", (DepartmentCategory)99));
    }

    [Fact]
    public void Create_rejects_tenant_zero()
    {
        // D-06: tenant 0 rows are quarantined, never assigned to a customer.
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Department.Create(0, "Ventas", DepartmentCategory.Administrative));
    }

    [Fact]
    public void Create_rejects_empty_or_oversized_name()
    {
        Assert.Throws<ArgumentException>(() => Department.Create(10, "  ", DepartmentCategory.Workshop));
        Assert.Throws<ArgumentException>(
            () => Department.Create(10, new string('x', 201), DepartmentCategory.Workshop));
    }

    [Fact]
    public void Normalize_trims_and_lowercases_for_uniqueness()
    {
        Assert.Equal("taller mecánico", Department.Normalize("  Taller Mecánico  "));
    }

    [Fact]
    public void Rename_updates_normalized_name()
    {
        Department department = Department.Create(10, "Ventas", DepartmentCategory.Administrative);
        department.Rename("Operaciones Norte");
        Assert.Equal("Operaciones Norte".Replace(" Norte", string.Empty, StringComparison.Ordinal) + " Norte", department.Name);
        Assert.Equal("operaciones norte", department.NormalizedName);
    }

    [Fact]
    public void Category_is_immutable_after_creation()
    {
        // The aggregate exposes no category mutator: dependent jobs/valuations never see a
        // silent category change (legacy defect).
        Department department = Department.Create(10, "Ventas", DepartmentCategory.Administrative);
        Assert.Equal(DepartmentCategory.Administrative, department.Category);
        Assert.True(department.IsActive);
        department.Deactivate();
        Assert.False(department.IsActive);
    }
}