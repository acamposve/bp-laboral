namespace Bplaboral.ServiceDefaults;

/// <summary>
/// Async-local allow-listed fields used by application code to enrich a log event.
/// No untyped dictionary or domain object is accepted.
/// </summary>
public static class SafeLogContext
{
    private static readonly AsyncLocal<SafeLogFields?> CurrentValue = new();

    internal static SafeLogFields? Current => CurrentValue.Value;

    public static IDisposable BeginScope(SafeLogFields fields)
    {
        ArgumentNullException.ThrowIfNull(fields);
        SafeLogFields? previous = CurrentValue.Value;
        CurrentValue.Value = fields;
        return new Scope(previous);
    }

    private sealed class Scope : IDisposable
    {
        private readonly SafeLogFields? previous;

        public Scope(SafeLogFields? previous)
        {
            this.previous = previous;
        }

        public void Dispose()
        {
            CurrentValue.Value = this.previous;
        }
    }
}