using Microsoft.AspNetCore.Identity;
using Starter.Application.Auth;

namespace Starter.Infrastructure.Auth;

/// <summary>ASP.NET Core Identity's hasher (PBKDF2, a salt per password).</summary>
internal sealed class PasswordHasher : IPasswordHasher
{
    private static readonly object NoUser = new();
    private static readonly PasswordHasher<object> Hasher = new();
    private static readonly string HashOfNobody = Hasher.HashPassword(NoUser, Guid.NewGuid().ToString());

    public string Hash(string password) => Hasher.HashPassword(NoUser, password);

    public bool Verify(string? hash, string password)
    {
        var result = Hasher.VerifyHashedPassword(NoUser, hash ?? HashOfNobody, password);
        return hash is not null && result is not PasswordVerificationResult.Failed;
    }
}
