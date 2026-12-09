namespace Bplaboral.Domain.Companies;

/// <summary>
/// Append-only profile/scale audit. Contains business values only, never credentials or PII.
/// </summary>
public sealed class CompanyProfileAudit
{
    private CompanyProfileAudit()
    {
    }

    private CompanyProfileAudit(
        long companyId,
        long actorUserId,
        string action,
        string? oldValue,
        string? newValue,
        DateTimeOffset createdAt)
    {
        this.CompanyId = companyId;
        this.ActorUserId = actorUserId;
        this.Action = action;
        this.OldValue = oldValue;
        this.NewValue = newValue;
        this.CreatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long CompanyId { get; private set; }

    public long ActorUserId { get; private set; }

    public string Action { get; private set; } = string.Empty;

    public string? OldValue { get; private set; }

    public string? NewValue { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static CompanyProfileAudit Create(
        long companyId,
        long actorUserId,
        string action,
        string? oldValue,
        string? newValue,
        DateTimeOffset now)
    {
        if (companyId <= 0 || actorUserId <= 0 || string.IsNullOrWhiteSpace(action))
        {
            throw new ArgumentException("Company audit identifiers and action are required.");
        }

        return new CompanyProfileAudit(companyId, actorUserId, action.Trim(), oldValue, newValue, now);
    }
}