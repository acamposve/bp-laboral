namespace Bplaboral.Application.Identity;

/// <summary>Modern password hashing boundary; implementations must never be reversible.</summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string passwordHash, string password);

    bool NeedsRehash(string passwordHash);
}