using LeaveManagement.Services;
using Xunit;

namespace LeaveManagement.Tests;

public class PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Hash_VerifyRoundTrip()
    {
        const string password = "Password123!";
        var hash = _hasher.Hash(password);
        Assert.True(_hasher.Verify(password, hash));
    }

    [Fact]
    public void Verify_RejectsWrongPassword()
    {
        var hash = _hasher.Hash("Password123!");
        Assert.False(_hasher.Verify("Password124!", hash));
    }

    [Fact]
    public void Verify_RejectsEmptyInput()
    {
        var hash = _hasher.Hash("Password123!");
        Assert.False(_hasher.Verify(string.Empty, hash));
        Assert.False(_hasher.Verify("Password123!", string.Empty));
    }

    [Fact]
    public void Hash_ProducesDifferentSalts()
    {
        var a = _hasher.Hash("Password123!");
        var b = _hasher.Hash("Password123!");
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Verify_RejectsMalformedHash()
    {
        Assert.False(_hasher.Verify("Password123!", "not.a.valid.hash"));
    }
}
