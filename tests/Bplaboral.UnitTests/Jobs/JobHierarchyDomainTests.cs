using Bplaboral.Domain.Departments;

namespace Bplaboral.UnitTests.Jobs;

/// <summary>Reporting-line invariants on the JobRole aggregate. Synthetic data only.</summary>
public sealed class JobHierarchyDomainTests
{
    private static JobRole CreateJob(long id = 0) =>
        JobRole.Create(10, 20, DepartmentCategory.Administrative, "Analista", null, null);

    [Fact]
    public void New_job_has_no_parent()
    {
        JobRole job = CreateJob();
        Assert.Null(job.ParentJobRoleId);
    }

    [Fact]
    public void AssignParent_sets_the_reporting_line()
    {
        JobRole job = CreateJob();
        job.AssignParent(77);
        Assert.Equal(77, job.ParentJobRoleId);
    }

    [Fact]
    public void AssignParent_rejects_self_reference()
    {
        JobRole job = CreateJob();
        // Id is 0 before persistence; simulate a persisted job via reflection-free path:
        // the guard compares against Id, so use a second job's identity semantics instead.
        Assert.Throws<ArgumentException>(() => job.AssignParent(job.Id));
    }

    [Fact]
    public void AssignParent_null_clears_the_reporting_line()
    {
        JobRole job = CreateJob();
        job.AssignParent(77);
        job.AssignParent(null);
        Assert.Null(job.ParentJobRoleId);
    }
}