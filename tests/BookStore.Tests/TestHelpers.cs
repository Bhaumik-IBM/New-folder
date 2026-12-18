using BookStore.Api.Data;
using BookStore.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Tests;

internal static class TestHelpers
{
    public static AppDbContext NewDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    public static Book AddBook(AppDbContext db, string title = "Title", decimal price = 100, int stock = 10,
        BookFormat format = BookFormat.Paperback, string category = "Self-help",
        string author = "Author", string language = "English")
    {
        var book = new Book
        {
            Title = title, Author = author, Publisher = "Pub", Category = category, Language = language,
            Isbn = Guid.NewGuid().ToString("N")[..13], Format = format, Price = price, Stock = stock
        };
        db.Books.Add(book);
        db.SaveChanges();
        return book;
    }
}
