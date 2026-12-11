namespace Bplaboral.Application.Authorization;

/// <summary>Slice 1 authorization resources.</summary>
public enum AuthorizationResource
{
    Company = 1,
    User = 2,
    Role = 3,
    Permission = 4,
    SharedCatalog = 5,
    ReferenceData = 6,
    Document = 7,
    Link = 8,
    Glossary = 9,
    Profile = 10,
    Platform = 11,
    Department = 12,
    Valuation = 15,
    SalaryBands = 16,
    Results = 17,
    Benefit = 18,
    Job = 13,
    Payroll = 14,
    Performance = 19,
}

/// <summary>Generic actions; resource-specific policies may restrict the action set.</summary>
public enum AuthorizationAction
{
    Read = 1,
    Create = 2,
    Update = 3,
    Delete = 4,
    Manage = 5,
}