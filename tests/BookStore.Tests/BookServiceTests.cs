using BookStore.Api.Domain;
using BookStore.Api.Dtos;
using BookStore.Api.Services;

namespace BookStore.Tests;

public class BookServiceTests
{
    [Fact]
    public async Task Search_FiltersByTitleOrAuthor_CaseInsensitive()
    {
        using var db = TestHelpers.NewDb();
        TestHelpers.AddBook(db, title: "The Art of Focus", author: "Arjun Patel");
        TestHelpers.AddBook(db, title: "Beneath the Stars", author: "Jessica Martin");
        var svc = new BookService(db);

        var byTitle = await svc.SearchAsync(new BookQuery { Search = "FOCUS" });
        var byAuthor = await svc.SearchAsync(new BookQuery { Search = "martin" });

        Assert.Single(byTitle.Items);
        Assert.Equal("The Art of Focus", byTitle.Items[0].Title);
        Assert.Single(byAuthor.Items);
    }

    [Fact]
    public async Task Search_AppliesCategoryFormatAndPriceFilters()
    {
        using var db = TestHelpers.NewDb();
        TestHelpers.AddBook(db, "A", price: 100, category: "Mystery", format: BookFormat.Hardcover);
        TestHelpers.AddBook(db, "B", price: 300, category: "Mystery", format: BookFormat.Paperback);
        TestHelpers.AddBook(db, "C", price: 200, category: "Romance", format: BookFormat.Paperback);
        var svc = new BookService(db);

        var result = await svc.SearchAsync(new BookQuery
        {
            Category = "mystery", Format = BookFormat.Paperback, MinPrice = 150, MaxPrice = 400
        });

        var only = Assert.Single(result.Items);
        Assert.Equal("B", only.Title);
    }

    [Fact]
    public async Task Search_SortsByPriceDescending()
    {
        using var db = TestHelpers.NewDb();
        TestHelpers.AddBook(db, "Cheap", price: 50);
        TestHelpers.AddBook(db, "Pricey", price: 500);
        var svc = new BookService(db);

        var result = await svc.SearchAsync(new BookQuery { Sort = "price_desc" });

        Assert.Equal(["Pricey", "Cheap"], result.Items.Select(i => i.Title));
    }

    [Fact]
    public async Task Search_PaginatesAndClampsPageSize()
    {
        using var db = TestHelpers.NewDb();
        for (var i = 0; i < 5; i++) TestHelpers.AddBook(db, $"Book {i}");
        var svc = new BookService(db);

        var page2 = await svc.SearchAsync(new BookQuery { Page = 2, PageSize = 2 });
        var clamped = await svc.SearchAsync(new BookQuery { PageSize = 1000 });

        Assert.Equal(5, page2.TotalCount);
        Assert.Equal(2, page2.Items.Count);
        Assert.Equal(50, clamped.PageSize);
    }

    [Fact]
    public async Task Get_UnknownId_ThrowsNotFound()
    {
        using var db = TestHelpers.NewDb();
        await Assert.ThrowsAsync<NotFoundException>(() => new BookService(db).GetAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Create_DuplicateIsbn_ThrowsConflict()
    {
        using var db = TestHelpers.NewDb();
        var svc = new BookService(db);
        var req = new CreateBookRequest
        {
            Title = "T", Author = "A", Publisher = "P", Isbn = "9780000000099",
            Category = "Mystery", Language = "English", Format = BookFormat.Paperback, Price = 10, Stock = 5
        };

        await svc.CreateAsync(req);

        await Assert.ThrowsAsync<ConflictException>(() => svc.CreateAsync(req));
    }

    [Fact]
    public async Task Create_EBook_IgnoresStockAndIsAlwaysInStock()
    {
        using var db = TestHelpers.NewDb();
        var req = new CreateBookRequest
        {
            Title = "T", Author = "A", Publisher = "P", Isbn = "9780000000100",
            Category = "Mystery", Language = "English", Format = BookFormat.EBook, Price = 10, Stock = 5
        };

        var dto = await new BookService(db).CreateAsync(req);

        Assert.True(dto.InStock);
        Assert.Equal(0, db.Books.Single().Stock);
    }
}
