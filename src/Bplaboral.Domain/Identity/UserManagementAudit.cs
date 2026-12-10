namespace Bplaboral.Domain.Identity;

/// <summary>
/// Append-only user-administration audit. It records role/status transitions, never passwords
/// or email addresses.
/// </summary>
public sealed class UserManagementAudit
{
    private UserManagementAudit()
    {
    }

    private UserManagementAudit(
        long tenantId,
        long actorUserId,
        long targetUserId,
        string action,
        string? oldValue,
        string? newValue,
        DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.ActorUserId = actorUserId;
        this.TargetUserId = targetUserId;
        this.Action = action;
        this.OldValue = oldValue;
        this.NewValue = newValue;
        this.CreatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long ActorUserId { get; private set; }

    public long TargetUserId { get; private set; }

    public string Action { get; private set; } = string.Empty;

    public string? OldValue { get; private set; }

    public string? NewValue { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static UserManagementAudit Create(
        long tenantId,
        long actorUserId,
        long targetUserId,
        string action,
        string? oldValue,
        string? newValue,
        DateTimeOffset now)
    {
        if (tenantId <= 0 || actorUserId <= 0 || targetUserId <= 0 || string.IsNullOrWhiteSpace(action))
        {
            throw new ArgumentException("Audit identifiers and action are required.");
        }

        return new UserManagementAudit(
            tenantId,
            actorUserId,
            targetUserId,
            action.Trim(),
            oldValue,
            newValue,
            now);
    }
}