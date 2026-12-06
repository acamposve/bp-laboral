namespace Bplaboral.IntegrationTests;

/// <summary>
/// Collection for tests that mutate process-wide environment variables.
/// </summary>
/// <remarks>
/// <c>Environment.SetEnvironmentVariable</c> is global state shared by every test in the
/// process, and xUnit runs each test class as its own collection in parallel with the others.
/// The design-time factory test clears <c>ConnectionStrings__Default</c>, which must not race
/// with any other collection.
/// </remarks>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class EnvironmentMutationCollection
{
    /// <summary>Collection name shared by the mutating test classes.</summary>
    public const string Name = "Environment variable mutation";
}