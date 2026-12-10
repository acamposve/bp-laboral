namespace Bplaboral.Domain.Payroll;

/// <summary>What a tenant-scoped period is for (PER-1).</summary>
public enum PeriodKind
{
    Payroll = 1,
    Benefit = 2,
    Evaluation = 3,
}

/// <summary>Explicit open/closed lifecycle (PER-2): closing is explicit, reopening is admin-only.</summary>
public enum PeriodStatus
{
    Open = 1,
    Closed = 2,
}