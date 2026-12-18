using BookStore.Api.Data;
using BookStore.Api.Domain;
using BookStore.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Api.Services;

public class BookService(AppDbContext db)
{
    private const int MaxPageSize = 50;

    public async Task<PagedResult<BookDto>> SearchAsync(BookQuery q, CancellationToken ct = default)
    {
        var page = Math.Max(q.Page, 1);
        var pageSize = Math.Clamp(q.PageSize, 1, MaxPageSize);

        var query = db.Books.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var s = q.Search.Trim().ToLower();
            query = query.Where(b => b.Title.ToLower().Contains(s) || b.Author.ToLower().Contains(s));
        }
        if (!string.IsNullOrWhiteSpace(q.Category))
        {
            var c = q.Category.Trim().ToLower();
            query = query.Where(b => b.Category.ToLower() == c);
        }
        if (!string.IsNullOrWhiteSpace(q.Language))
        {
            var l = q.Language.Trim().ToLower();
            query = query.Where(b => b.Language.ToLower() == l);
        }
        if (q.Format is not null) query = query.Where(b => b.Format == q.Format);
        if (q.MinPrice is not null) query = query.Where(b => b.Price >= q.MinPrice);
        if (q.MaxPrice is not null) query = query.Where(b => b.Price <= q.MaxPrice);

        IOrderedQueryable<Book> ordered = q.Sort?.ToLowerInvariant() switch
        {
            "price_asc" => query.OrderBy(b => b.Price),
            "price_desc" => query.OrderByDescending(b => b.Price),
            "newest" => query.OrderByDescending(b => b.CreatedAt),
            _ => query.OrderBy(b => b.Title)
        };

        var total = await query.CountAsync(ct);
        var books = await ordered.ThenBy(b => b.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<BookDto>(books.Select(ToDto).ToList(), page, pageSize, total);
    }

    public async Task<BookDto> GetAsync(Guid id, CancellationToken ct = default)
    {
        var book = await db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, ct)
                   ?? throw new NotFoundException("Book not found.");
        return ToDto(book);
    }

    public async Task<BookDto> CreateAsync(CreateBookRequest req, CancellationToken ct = default)
    {
        var isbn = req.Isbn.Trim();
        if (await db.Books.AnyAsync(b => b.Isbn == isbn, ct))
            throw new ConflictException("A book with this ISBN already exists.");

        var book = new Book
        {
            Title = req.Title.Trim(),
            Author = req.Author.Trim(),
            Publisher = req.Publisher.Trim(),
            Isbn = isbn,
            Category = req.Category.Trim(),
            Language = req.Language.Trim(),
            Format = req.Format,
            Price = req.Price,
            Stock = req.Format == BookFormat.EBook ? 0 : req.Stock
        };
        db.Books.Add(book);
        await db.SaveChangesAsync(ct);
        return ToDto(book);
    }

    public static BookDto ToDto(Book b) => new(
        b.Id, b.Title, b.Author, b.Publisher, b.Isbn, b.Category, b.Language,
        b.Format.ToString(), b.Price, b.Format == BookFormat.EBook || b.Stock > 0);
}
