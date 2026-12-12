namespace Bplaboral.Application.Identity;

/// <summary>
/// The single e-mail shape rule of the product. Registration and the account profile both accept an
/// address, so they must not each carry their own definition of "valid": one rule, one place.
/// </summary>
/// <remarks>
/// This is a syntactic check only, deliberately narrow: it accepts what <see cref="System.Net.Mail.MailAddress"/>
/// round-trips exactly, so an address with a display name, comments or trailing text is rejected
/// instead of being silently normalized into something the owner did not type. It is not a
/// deliverability check — nothing here proves the mailbox exists.
/// </remarks>
public static class EmailPolicy
{
    /// <summary>RFC 5321 limits an address to 320 octets including the domain.</summary>
    public const int MaximumLength = 320;

    public static bool IsAcceptable(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > MaximumLength)
        {
            return false;
        }

        try
        {
            var address = new System.Net.Mail.MailAddress(email.Trim());
            return string.Equals(address.Address, email.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>The comparison key stored in <c>NormalizedEmail</c>.</summary>
    public static string Normalize(string email) => email.Trim().ToLowerInvariant();
}