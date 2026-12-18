using BookStore.Api.Dtos;
using BookStore.Api.Security;
using BookStore.Api.Services;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace BookStore.Tests;

public class AuthServiceTests
{
    private static readonly JwtOptions Jwt = new()
    {
        Issuer = "test-issuer", Audience = "test-audience", Key = new string('k', 48), ExpiryMinutes = 5
    };

    private static AuthService NewService(BookStore.Api.Data.AppDbContext db) =>
        new(db, new JwtTokenService(Options.Create(Jwt)));

    private static RegisterRequest Reg(string email = "User@Example.com", string pw = "CorrectHorse123") =>
        new() { Email = email, Password = pw };

    [Fact]
    public async Task Register_StoresHashedPassword_AndNormalizesEmail()
    {
        using var db = TestHelpers.NewDb();

        var user = await NewService(db).RegisterAsync(Reg());

        Assert.Equal("user@example.com", user.Email);
        Assert.Equal("Customer", user.Role);
        var stored = db.Users.Single();
        Assert.NotEqual("CorrectHorse123", stored.PasswordHash);
        Assert.StartsWith("v1.", stored.PasswordHash);
    }

    [Fact]
    public async Task Register_DuplicateEmail_ThrowsConflict_EvenWithDifferentCase()
    {
        using var db = TestHelpers.NewDb();
        var svc = NewService(db);
        await svc.RegisterAsync(Reg("a@b.com"));

        await Assert.ThrowsAsync<ConflictException>(() => svc.RegisterAsync(Reg("A@B.COM")));
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsJwtWithSubRoleAndIssuer()
    {
        using var db = TestHelpers.NewDb();
        var svc = NewService(db);
        var user = await svc.RegisterAsync(Reg());

        var token = await svc.LoginAsync(new LoginRequest { Email = "USER@example.com", Password = "CorrectHorse123" });

        Assert.NotNull(token);
        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token!.AccessToken);
        Assert.Equal(user.Id.ToString(), jwt.Subject);
        Assert.Equal("test-issuer", jwt.Issuer);
        Assert.Contains("test-audience", jwt.Audiences);
        Assert.Equal("Customer", jwt.GetClaim("role").Value);
        Assert.True(token.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsNull()
    {
        using var db = TestHelpers.NewDb();
        var svc = NewService(db);
        await svc.RegisterAsync(Reg());

        var token = await svc.LoginAsync(new LoginRequest { Email = "user@example.com", Password = "wrong-password" });

        Assert.Null(token);
    }

    [Fact]
    public async Task Login_UnknownUser_ReturnsNull()
    {
        using var db = TestHelpers.NewDb();

        var token = await NewService(db).LoginAsync(new LoginRequest { Email = "nobody@example.com", Password = "whatever12345" });

        Assert.Null(token);
    }

    [Fact]
    public void PasswordHasher_VerifiesCorrectAndRejectsWrong_WithUniqueSalts()
    {
        var h1 = Pbkdf2PasswordHasher.Hash("secret-password");
        var h2 = Pbkdf2PasswordHasher.Hash("secret-password");

        Assert.NotEqual(h1, h2);
        Assert.True(Pbkdf2PasswordHasher.Verify("secret-password", h1));
        Assert.False(Pbkdf2PasswordHasher.Verify("other", h1));
        Assert.False(Pbkdf2PasswordHasher.Verify("secret-password", "garbage"));
    }
}
