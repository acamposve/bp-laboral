namespace Bplaboral.Domain.Departments;

/// <summary>
/// T2-06: structured job-description sections replacing the legacy 109/111 flat columns.
/// Single-value sections (purpose, approvals) hold one ordered item; repeated legacy fields
/// (10 functions, 15 activities, ...) become ordered collections that preserve order.
/// </summary>
public enum JobDescriptionSection
{
    Purpose = 1,
    Functions = 2,
    Activities = 3,
    Competencies = 4,
    Requirements = 5,
    Environment = 6,
    Risks = 7,
    Approvals = 8,
}

/// <summary>Explicit draft/complete state (T2-07): completion is never inferred.</summary>
public enum JobDescriptionStatus
{
    Draft = 1,
    Complete = 2,
}