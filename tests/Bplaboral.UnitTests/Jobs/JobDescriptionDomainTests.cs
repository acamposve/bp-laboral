using Bplaboral.Domain.Departments;

namespace Bplaboral.UnitTests.Jobs;

/// <summary>T2-06: structured job-description invariants. Synthetic data only.</summary>
public sealed class JobDescriptionDomainTests
{
    [Fact]
    public void Create_rejects_invalid_identifiers_or_category()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => JobDescription.Create(0, 5, DepartmentCategory.Administrative));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobDescription.Create(10, 0, DepartmentCategory.Administrative));
        Assert.Throws<ArgumentOutOfRangeException>(() => JobDescription.Create(10, 5, (DepartmentCategory)99));
    }

    [Fact]
    public void Starts_as_draft()
    {
        JobDescription description = JobDescription.Create(10, 5, DepartmentCategory.Administrative);
        Assert.Equal(JobDescriptionStatus.Draft, description.Status);
    }

    [Fact]
    public void Admin_renders_six_sections_and_workshop_eight()
    {
        Assert.Equal(6, JobDescription.RelevantSections(DepartmentCategory.Administrative).Count);
        Assert.Equal(8, JobDescription.RelevantSections(DepartmentCategory.Workshop).Count);
        Assert.Contains(JobDescriptionSection.Environment, JobDescription.RelevantSections(DepartmentCategory.Workshop));
        Assert.Contains(JobDescriptionSection.Risks, JobDescription.RelevantSections(DepartmentCategory.Workshop));
        Assert.DoesNotContain(JobDescriptionSection.Environment, JobDescription.RelevantSections(DepartmentCategory.Administrative));
    }

    [Fact]
    public void Workshop_requires_environment_and_risks_to_complete()
    {
        Assert.Contains(JobDescriptionSection.Environment, JobDescription.RequiredSections(DepartmentCategory.Workshop));
        Assert.Contains(JobDescriptionSection.Risks, JobDescription.RequiredSections(DepartmentCategory.Workshop));
        Assert.DoesNotContain(JobDescriptionSection.Environment, JobDescription.RequiredSections(DepartmentCategory.Administrative));
    }

    [Fact]
    public void Single_value_sections_allow_one_item_only()
    {
        Assert.Equal(1, JobDescription.MaxItems(JobDescriptionSection.Purpose));
        Assert.Equal(1, JobDescription.MaxItems(JobDescriptionSection.Approvals));
        Assert.Equal(JobDescription.MaxItemsPerSection, JobDescription.MaxItems(JobDescriptionSection.Functions));
        Assert.Equal(JobDescription.MaxItemsPerSection, JobDescription.MaxItems(JobDescriptionSection.Activities));
    }

    [Fact]
    public void Items_reject_empty_or_oversized_text()
    {
        Assert.Throws<ArgumentException>(
            () => JobDescriptionItem.Create(10, 5, JobDescriptionSection.Purpose, 0, "   "));
        Assert.Throws<ArgumentException>(
            () => JobDescriptionItem.Create(10, 5, JobDescriptionSection.Functions, 0, new string('x', 1001)));
        JobDescriptionItem item = JobDescriptionItem.Create(10, 5, JobDescriptionSection.Functions, 0, "  Función principal  ");
        Assert.Equal("Función", item.Text[..7]);
        Assert.Equal(0, item.Position);
    }

    [Fact]
    public void Status_transitions_are_explicit()
    {
        JobDescription description = JobDescription.Create(10, 5, DepartmentCategory.Workshop);
        Assert.Equal(JobDescriptionStatus.Draft, description.Status);
        description.MarkComplete();
        Assert.Equal(JobDescriptionStatus.Complete, description.Status);
        description.MarkDraft();
        Assert.Equal(JobDescriptionStatus.Draft, description.Status);
    }
}