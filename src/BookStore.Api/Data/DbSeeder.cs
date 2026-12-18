using BookStore.Api.Domain;
using BookStore.Api.Security;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Api.Data;

/// <summary>Development-only seed data. Admin is created only if Seed:AdminEmail/Seed:AdminPassword are configured.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, IConfiguration config)
    {
        await db.Database.EnsureCreatedAsync();

        if (!await db.Books.AnyAsync())
        {
            db.Books.AddRange(
                new Book { Title = "The Art of Focus", Author = "Arjun Patel", Publisher = "ABC Publishers", Isbn = "9780000000011", Category = "Self-help", Format = BookFormat.Paperback, Price = 399, Stock = 50 },
                new Book { Title = "The Path to Success", Author = "James Wright", Publisher = "ABC Publishers", Isbn = "9780000000028", Category = "Self-help", Format = BookFormat.Paperback, Price = 359, Stock = 40 },
                new Book { Title = "Joy of Minimalism", Author = "Daniel Reed", Publisher = "ABC Publishers", Isbn = "9780000000035", Category = "Self-help", Format = BookFormat.Paperback, Price = 149, Stock = 80 },
                new Book { Title = "The Vanishing House", Author = "Clara Nelson", Publisher = "Nightfall Press", Isbn = "9780000000042", Category = "Mystery", Format = BookFormat.EBook, Price = 99, Stock = 0 });
        }

        var adminEmail = config["Seed:AdminEmail"];
        var adminPassword = config["Seed:AdminPassword"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword)
            && !await db.Users.AnyAsync(u => u.Role == Roles.Admin))
        {
            db.Users.Add(new User
            {
                Email = adminEmail.Trim().ToLowerInvariant(),
                PasswordHash = Pbkdf2PasswordHasher.Hash(adminPassword),
                Role = Roles.Admin
            });
        }

        await db.SaveChangesAsync();
    }
}
