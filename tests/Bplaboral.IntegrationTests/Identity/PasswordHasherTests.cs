using Bplaboral.Application.Identity;
using Bplaboral.Infrastructure.Identity;

namespace Bplaboral.IntegrationTests.Identity;

public sealed class PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher hasher = new();

    [Fact]
    public void Hash_is_not_the_plaintext_and_verifies()
    {
        string password = "Synthetic-Pass-123!";
        string hash = this.hasher.Hash(password);

        Assert.DoesNotContain(password, hash, StringComparison.Ordinal);
        Assert.True(this.hasher.Verify(hash, password));
        Assert.False(this.hasher.Verify(hash, "Wrong-Pass-123!"));
    }

    [Fact]
    public void Two_hashes_of_the_same_password_use_different_salts()
    {
        string password = "Synthetic-Pass-123!";
        Assert.NotEqual(this.hasher.Hash(password), this.hasher.Hash(password));
    }

    [Fact]
    public void Malformed_hash_is_rejected()
    {
        Assert.False(this.hasher.Verify("not-a-hash", "Synthetic-Pass-123!"));
        Assert.True(this.hasher.NeedsRehash("not-a-hash"));
    }

    [Fact]
    public void Password_policy_rejects_weak_values_and_accepts_strong_shape()
    {
        Assert.False(PasswordPolicy.IsAcceptable("short"));
        Assert.False(PasswordPolicy.IsAcceptable("alllowercase123!"));
        Assert.False(PasswordPolicy.IsAcceptable("ALLUPPERCASE123!"));
        Assert.False(PasswordPolicy.IsAcceptable("NoDigitsHere!"));
        Assert.False(PasswordPolicy.IsAcceptable("NoSymbols12345"));
        Assert.True(PasswordPolicy.IsAcceptable("Synthetic-Pass-123!"));
    }
}