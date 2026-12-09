namespace Bplaboral.Application.Identity;

/// <summary>Minimum trial-password policy for new credentials.</summary>
public static class PasswordPolicy
{
    public const int MinimumLength = 12;

    public static bool IsAcceptable(string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < MinimumLength)
        {
            return false;
        }

        bool hasUpper = password.Any(char.IsUpper);
        bool hasLower = password.Any(char.IsLower);
        bool hasDigit = password.Any(char.IsDigit);
        bool hasSymbol = password.Any(character => !char.IsLetterOrDigit(character));

        return hasUpper && hasLower && hasDigit && hasSymbol;
    }
}