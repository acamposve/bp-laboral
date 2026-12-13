using Bplaboral.Domain.Benefits;

namespace Bplaboral.UnitTests.Benefits;

/// <summary>T4-01/T4-04 domain rules for organizational levels and their assignments. Synthetic data only.</summary>
public sealed class OrganizationalLevelTests
{
    [Fact]
    public void Level_normalizes_the_name_and_validates_the_order()
    {
        OrganizationalLevel level = OrganizationalLevel.Create(10, "  Operativo  ", 3, DateTimeOffset.UnixEpoch);

        Assert.Equal("Operativo", level.Name);
        Assert.Equal("OPERATIVO", level.NormalizedName);
        Assert.Equal(3, level.Order);
        Assert.True(level.IsActive);

        Assert.Throws<ArgumentException>(() => OrganizationalLevel.Create(10, " ", 1, DateTimeOffset.UnixEpoch));
        Assert.Throws<ArgumentOutOfRangeException>(() => OrganizationalLevel.Create(10, "Nivel", -1, DateTimeOffset.UnixEpoch));
        Assert.Throws<ArgumentOutOfRangeException>(() => OrganizationalLevel.Create(10, "Nivel", 1000, DateTimeOffset.UnixEpoch));
        Assert.Throws<ArgumentOutOfRangeException>(() => OrganizationalLevel.Create(0, "Nivel", 1, DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void Level_deactivation_is_idempotent_and_reversible()
    {
        OrganizationalLevel level = OrganizationalLevel.Create(10, "Operativo", 1, DateTimeOffset.UnixEpoch);

        level.Deactivate(DateTimeOffset.UnixEpoch.AddDays(1));
        Assert.False(level.IsActive);
        level.Deactivate(DateTimeOffset.UnixEpoch.AddDays(2));
        Assert.False(level.IsActive);

        level.Reactivate(DateTimeOffset.UnixEpoch.AddDays(3));
        Assert.True(level.IsActive);
        level.Reactivate(DateTimeOffset.UnixEpoch.AddDays(4));
        Assert.True(level.IsActive);
    }

    [Fact]
    public void Level_update_revalidates_name_and_order()
    {
        OrganizationalLevel level = OrganizationalLevel.Create(10, "Operativo", 1, DateTimeOffset.UnixEpoch);

        level.Update(" Directivo ", 0, DateTimeOffset.UnixEpoch.AddDays(1));
        Assert.Equal("Directivo", level.Name);
        Assert.Equal("DIRECTIVO", level.NormalizedName);
        Assert.Equal(0, level.Order);

        Assert.Throws<ArgumentException>(() => level.Update("", 0, DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void Assignment_requires_a_tenant_benefit_and_level()
    {
        BenefitLevelAssignment assignment = BenefitLevelAssignment.Create(10, 20, 30, DateTimeOffset.UnixEpoch);
        Assert.Equal(10, assignment.TenantId);
        Assert.Equal(20, assignment.BenefitId);
        Assert.Equal(30, assignment.LevelId);

        Assert.Throws<ArgumentOutOfRangeException>(() => BenefitLevelAssignment.Create(0, 20, 30, DateTimeOffset.UnixEpoch));
        Assert.Throws<ArgumentOutOfRangeException>(() => BenefitLevelAssignment.Create(10, 0, 30, DateTimeOffset.UnixEpoch));
        Assert.Throws<ArgumentOutOfRangeException>(() => BenefitLevelAssignment.Create(10, 20, 0, DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void Audit_requires_a_known_action_and_a_positive_actor()
    {
        BenefitLevelAudit audit = BenefitLevelAudit.Create(
            10, 20, 30, BenefitLevelAuditAction.Added, null, DateTimeOffset.UnixEpoch);
        Assert.Null(audit.ActorUserId);
        Assert.Equal(BenefitLevelAuditAction.Added, audit.Action);

        Assert.Throws<ArgumentOutOfRangeException>(() => BenefitLevelAudit.Create(
            10, 20, 30, BenefitLevelAuditAction.Added, 0, DateTimeOffset.UnixEpoch));
        Assert.Throws<ArgumentOutOfRangeException>(() => BenefitLevelAudit.Create(
            10, 20, 30, (BenefitLevelAuditAction)99, 7, DateTimeOffset.UnixEpoch));
    }
}