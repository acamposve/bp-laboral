namespace Bplaboral.WebTests;

/// <summary>
/// Collection for tests that mutate process-wide environment variables.
/// </summary>
/// <remarks>
/// <c>Environment.SetEnvironmentVariable</c> is global state shared by every test in the
/// process, and xUnit runs each test class as its own collection in parallel with the others.
/// A test that clears <c>ConnectionStrings__Default</c> would therefore race with the hosts
/// other classes build. <see cref="CollectionDefinitionAttribute.DisableParallelization"/>
/// moves this collection to xUnit's sequential pass so no other collection can observe the
/// temporary value.
/// </remarks>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class EnvironmentMutationCollection
{
    /// <summary>Collection name shared by the mutating test classes.</summary>
    public const string Name = "Environment variable mutation";
}