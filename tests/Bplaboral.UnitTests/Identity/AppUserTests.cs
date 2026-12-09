using Bplaboral.Domain.Identity;

namespace Bplaboral.UnitTests.Identity;

public sealed class AppUserTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Trial_user_gets_thirty_days_and_is_active()
    {
        AppUser user = AppUser.CreateTrial(10, "user@example.invalid", "USER@EXAMPLE.INVALID", "hash", Now);

        Assert.True(user.IsTrial);
        Assert.Equal(Now.AddDays(30), user.TrialEndsAtUtc);
        Assert.Equal(UserStatus.Active, user.Status);
        Assert.Equal(SignInBlockReason.None, user.GetSignInBlockReason(Now));
    }

    [Fact]
    public void Expired_trial_is_blocked()
    {
        AppUser user = AppUser.CreateTrial(10, "user@example.invalid", "USER@EXAMPLE.INVALID", "hash", Now);

        Assert.Equal(SignInBlockReason.TrialExpired, user.GetSignInBlockReason(Now.AddDays(31)));
    }

    [Fact]
    public void Inactive_user_is_blocked()
    {
        AppUser user = AppUser.CreateTrial(10, "user@example.invalid", "USER@EXAMPLE.INVALID", "hash", Now);
        user.Deactivate(Now);

        Assert.Equal(SignInBlockReason.Inactive, user.GetSignInBlockReason(Now));
    }

    [Fact]
    public void Five_failures_lock_the_account_and_success_resets()
    {
        AppUser user = AppUser.CreateTrial(10, "user@example.invalid", "USER@EXAMPLE.INVALID", "hash", Now);

        for (int attempt = 1; attempt < 5; attempt++)
        {
            Assert.False(user.RecordFailedLogin(Now));
        }

        Assert.True(user.RecordFailedLogin(Now));
        Assert.Equal(SignInBlockReason.LockedOut, user.GetSignInBlockReason(Now));
        Assert.Equal(5, user.FailedLoginCount);

        Assert.False(user.RecordFailedLogin(Now.AddMinutes(16)));
        Assert.Equal(1, user.FailedLoginCount);

        user.RecordSuccessfulLogin(Now.AddMinutes(16));
        Assert.Equal(0, user.FailedLoginCount);
        Assert.Null(user.LockoutEndUtc);
        Assert.Equal(SignInBlockReason.None, user.GetSignInBlockReason(Now.AddMinutes(16)));
    }
}