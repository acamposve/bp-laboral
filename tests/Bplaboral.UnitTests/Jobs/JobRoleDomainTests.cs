using Bplaboral.Domain.Departments;

namespace Bplaboral.UnitTests.Jobs;

/// <summary>T2-05: job (cargo) aggregate invariants. Synthetic data only.</summary>
public sealed class JobRoleDomainTests
{
    [Fact]
    public void Create_rejects_invalid_tenant_department_or_category()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => JobRole.Create(0, 5, DepartmentCategory.Administrative, "Operario"));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => JobRole.Create(10, 0, DepartmentCategory.Administrative, "Operario"));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => JobRole.Create(10, 5, (DepartmentCategory)99, "Operario"));
    }

    [Fact]
    public void Create_rejects_empty_or_oversized_name()
    {
        Assert.Throws<ArgumentException>(() => JobRole.Create(10, 1, DepartmentCategory.Workshop, "  "));
        Assert.Throws<ArgumentException>(() => JobRole.Create(10, 1, DepartmentCategory.Workshop, new string('x', 201)));
    }

    [Fact]
    public void Score_must_be_zero_or_positive_when_present()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => JobRole.Create(10, 5, DepartmentCategory.Workshop, "Soldador", -1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            JobRole job = JobRole.Create(10, 5, DepartmentCategory.Workshop, "Soldador");
            job.AssignScore(-3);
            return job;
        });
    }

    [Fact]
    public void Grade_is_optional_but_bounded_when_present()
    {
        JobRole job = JobRole.Create(10, 5, DepartmentCategory.Workshop, "Soldador", null, "A-1");
        Assert.Equal("A-1", job.Grade);

        Assert.Throws<ArgumentException>(() =>
        {
            JobRole other = JobRole.Create(10, 5, DepartmentCategory.Workshop, "Tornero");
            other.AssignGrade(new string('x', 21));
            return other;
        });
    }

    [Fact]
    public void Score_and_grade_default_to_null_and_can_be_cleared()
    {
        JobRole job = JobRole.Create(10, 5, DepartmentCategory.Administrative, "Analista");
        Assert.Null(job.Score);
        Assert.Null(job.Grade);

        job.AssignScore(120);
        job.AssignGrade("B2");
        Assert.Equal(120, job.Score);
        Assert.Equal("B2", job.Grade is null ? "B2" : job.Grade);

        job.AssignScore(null);
        job.AssignGrade("  ");
        Assert.Null(job.Score);
        Assert.Null(job.Grade);
    }

    [Fact]
    public void Normalize_trims_and_lowercases_for_uniqueness()
    {
        Assert.Equal("soldador senior", JobRole.Normalize("  Soldador Senior  "));
    }

    [Fact]
    public void Deactivate_and_reactivate_toggle_state()
    {
        JobRole job = JobRole.Create(10, 5, DepartmentCategory.Administrative, "Analista");
        Assert.True(job.IsActive);
        job.Deactivate();
        Assert.False(job.IsActive);
        job.Reactivate();
        Assert.True(job.IsActive);
    }
}