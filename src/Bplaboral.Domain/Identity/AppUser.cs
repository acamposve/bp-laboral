namespace Bplaboral.Domain.Identity;

/// <summary>User lifecycle state. Inactive users cannot authenticate.</summary>
public enum UserStatus
{
    Active = 1,
    Inactive = 2,
}

/// <summary>Slice 1 roles; permissions are still expressed as explicit claims.</summary>
public enum UserRole
{
    Trial = 1,
    Customer = 2,
    PlatformAdmin = 3,

    /// <summary>
    /// H-3: administrator of a customer tenant. Grants the tenant-scoped policies from the
    /// signed D-07 catalog; never the platform-admin role or reference-data management.
    /// </summary>
    TenantAdmin = 4,
}

/// <summary>Why a sign-in attempt must be rejected before checking the password.</summary>
public enum SignInBlockReason
{
    None = 0,
    Inactive = 1,
    TrialExpired = 2,
    LockedOut = 3,
}

/// <summary>
/// Application user with modern password hash, lockout counters and an optional 30-day trial.
/// The legacy reversible credential is never stored here.
/// </summary>
public sealed class AppUser
{
    public const int DefaultLockoutThreshold = 5;
    public static readonly TimeSpan DefaultLockoutDuration = TimeSpan.FromMinutes(15);
    public const int TrialDays = 30;

    private AppUser()
    {
    }

    private AppUser(
        long tenantId,
        string email,
        string normalizedEmail,
        string passwordHash,
        UserRole role,
        bool isTrial,
        DateTimeOffset? trialEndsAtUtc,
        bool requiresPasswordReset,
        DateTimeOffset createdAt)
    {
        this.TenantId = tenantId;
        this.Email = email;
        this.NormalizedEmail = normalizedEmail;
        this.PasswordHash = passwordHash;
        this.Role = role;
        this.IsTrial = isTrial;
        this.TrialEndsAtUtc = trialEndsAtUtc;
        this.RequiresPasswordReset = requiresPasswordReset;
        this.Status = UserStatus.Active;
        this.SecurityStamp = 1;
        this.CreatedAt = createdAt;
        this.UpdatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public string Email { get; private set; } = string.Empty;

    public string NormalizedEmail { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    public UserStatus Status { get; private set; }

    public bool IsTrial { get; private set; }

    public DateTimeOffset? TrialEndsAtUtc { get; private set; }

    /// <summary>True when the account still depends on a legacy credential and must reset.</summary>
    public bool RequiresPasswordReset { get; private set; }

    public int FailedLoginCount { get; private set; }

    public DateTimeOffset? LockoutEndUtc { get; private set; }

    public DateTimeOffset? LastLoginAtUtc { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>
    /// Rotates on role, status, password or email changes so cookie validation can reject
    /// tickets issued before the change (H-4: immediate session revocation).
    /// </summary>
    public long SecurityStamp { get; private set; }

    public static AppUser CreateTrial(
        long tenantId,
        string email,
        string normalizedEmail,
        string passwordHash,
        DateTimeOffset now)
    {
        return Create(
            tenantId,
            email,
            normalizedEmail,
            passwordHash,
            UserRole.Trial,
            isTrial: true,
            trialEndsAtUtc: now.AddDays(TrialDays),
            requiresPasswordReset: false,
            now);
    }

    public static AppUser Create(
        long tenantId,
        string email,
        string normalizedEmail,
        string passwordHash,
        UserRole role,
        bool isTrial,
        DateTimeOffset? trialEndsAtUtc,
        bool requiresPasswordReset,
        DateTimeOffset now)
    {
        // Tenant 0 is the preserved reference/test sentinel; negative ids are invalid.
        if (tenantId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(normalizedEmail))
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("A password hash is required.", nameof(passwordHash));
        }

        if (isTrial && trialEndsAtUtc is null)
        {
            throw new ArgumentException("A trial requires an end date.", nameof(trialEndsAtUtc));
        }

        return new AppUser(
            tenantId,
            email.Trim(),
            normalizedEmail.Trim().ToLowerInvariant(),
            passwordHash,
            role,
            isTrial,
            trialEndsAtUtc,
            requiresPasswordReset,
            now);
    }

    public SignInBlockReason GetSignInBlockReason(DateTimeOffset now)
    {
        if (this.Status != UserStatus.Active)
        {
            return SignInBlockReason.Inactive;
        }

        if (this.IsTrial && (this.TrialEndsAtUtc is null || this.TrialEndsAtUtc <= now))
        {
            return SignInBlockReason.TrialExpired;
        }

        if (this.LockoutEndUtc is not null && this.LockoutEndUtc > now)
        {
            return SignInBlockReason.LockedOut;
        }

        return SignInBlockReason.None;
    }

    public bool RecordFailedLogin(
        DateTimeOffset now,
        int threshold = DefaultLockoutThreshold,
        TimeSpan? lockoutDuration = null)
    {
        if (threshold < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(threshold));
        }

        if (this.LockoutEndUtc is not null && this.LockoutEndUtc <= now)
        {
            this.FailedLoginCount = 0;
            this.LockoutEndUtc = null;
        }

        this.FailedLoginCount++;
        this.UpdatedAt = now;
        if (this.FailedLoginCount >= threshold)
        {
            this.LockoutEndUtc = now.Add(lockoutDuration ?? DefaultLockoutDuration);
            return true;
        }

        return false;
    }

    public void RecordSuccessfulLogin(DateTimeOffset now)
    {
        this.FailedLoginCount = 0;
        this.LockoutEndUtc = null;
        this.LastLoginAtUtc = now;
        this.UpdatedAt = now;
    }

    public void ReplacePasswordHash(string passwordHash, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("A password hash is required.", nameof(passwordHash));
        }

        this.PasswordHash = passwordHash;
        this.RequiresPasswordReset = false;
        this.SecurityStamp++;
        this.UpdatedAt = now;
    }

    public void Deactivate(DateTimeOffset now)
    {
        this.Status = UserStatus.Inactive;
        this.SecurityStamp++;
        this.UpdatedAt = now;
    }

    public void Activate(DateTimeOffset now)
    {
        this.Status = UserStatus.Active;
        this.SecurityStamp++;
        this.UpdatedAt = now;
    }

    public void ChangeRole(UserRole role, DateTimeOffset now)
    {
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role));
        }

        this.Role = role;
        this.SecurityStamp++;
        this.UpdatedAt = now;
    }

    public void ChangeEmail(string email, string normalizedEmail, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(normalizedEmail))
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        this.Email = email.Trim();
        this.NormalizedEmail = normalizedEmail.Trim().ToLowerInvariant();
        this.SecurityStamp++;
        this.UpdatedAt = now;
    }
}