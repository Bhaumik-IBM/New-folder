using BookStore.Api.Data;
using BookStore.Api.Domain;
using BookStore.Api.Dtos;
using BookStore.Api.Security;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Api.Services;

public class AuthService(AppDbContext db, JwtTokenService tokens)
{
    public async Task<UserDto> RegisterAsync(RegisterRequest req, CancellationToken ct = default)
    {
        var email = Normalize(req.Email);
        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("Unable to register with the supplied details.");

        var user = new User { Email = email, PasswordHash = Pbkdf2PasswordHasher.Hash(req.Password) };
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return new UserDto(user.Id, user.Email, user.Role);
    }

    /// <summary>Returns null on any credential failure (caller maps to 401 with a generic message).</summary>
    public async Task<TokenResponse?> LoginAsync(LoginRequest req, CancellationToken ct = default)
    {
        var email = Normalize(req.Email);
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is null || !Pbkdf2PasswordHasher.Verify(req.Password, user.PasswordHash))
            return null;

        var (token, expires) = tokens.CreateToken(user);
        return new TokenResponse(token, expires);
    }

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
