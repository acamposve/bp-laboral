namespace Bplaboral.Application.Departments;

/// <summary>Current authenticated user id resolved from claims, never from a form/query.</summary>
public interface ICurrentUserAccessor
{
    long? UserId { get; }
}