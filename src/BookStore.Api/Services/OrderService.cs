using BookStore.Api.Data;
using BookStore.Api.Domain;
using BookStore.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Api.Services;

/// <summary>
/// POC scope: price snapshot, stock check/decrement and cancel. Payment, tax, coupons and shipping
/// are intentionally not modelled here.
/// </summary>
public class OrderService(AppDbContext db)
{
    public async Task<OrderDto> PlaceAsync(Guid userId, PlaceOrderRequest req, CancellationToken ct = default)
    {
        // Merge duplicate lines for the same book.
        var wanted = req.Items
            .GroupBy(i => i.BookId)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));

        var ids = wanted.Keys.ToList();
        var books = await db.Books.Where(b => ids.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);
        if (books.Count != ids.Count)
            throw new DomainException("One or more books are unavailable.");

        var order = new Order { UserId = userId, ShippingAddress = ToAddress(req.ShippingAddress) };

        foreach (var (bookId, qty) in wanted)
        {
            var book = books[bookId];
            if (qty > 10)
                throw new DomainException($"Maximum 10 copies per book ('{book.Title}').");

            if (book.Format != BookFormat.EBook)
            {
                if (book.Stock < qty)
                    throw new DomainException($"Insufficient stock for '{book.Title}'.");
                book.Stock -= qty;
            }

            order.Lines.Add(new OrderLine
            {
                OrderId = order.Id,
                BookId = book.Id,
                Title = book.Title,
                Format = book.Format,
                UnitPrice = book.Price,
                Quantity = qty
            });
        }

        // Total is always computed server-side from snapshotted prices.
        order.Total = order.Lines.Sum(l => l.UnitPrice * l.Quantity);

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);
        return ToDto(order);
    }

    public async Task<IReadOnlyList<OrderDto>> ListAsync(Guid userId, CancellationToken ct = default)
    {
        var orders = await db.Orders.AsNoTracking().Include(o => o.Lines)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(ct);
        return orders.Select(ToDto).ToList();
    }

    public async Task<OrderDto> GetAsync(Guid userId, Guid orderId, CancellationToken ct = default)
    {
        var order = await db.Orders.AsNoTracking().Include(o => o.Lines)
                        .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, ct)
                    ?? throw new NotFoundException("Order not found.");
        return ToDto(order);
    }

    public async Task<OrderDto> CancelAsync(Guid userId, Guid orderId, CancellationToken ct = default)
    {
        var order = await db.Orders.Include(o => o.Lines)
                        .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, ct)
                    ?? throw new NotFoundException("Order not found.");

        if (order.Status != OrderStatus.Placed)
            throw new DomainException("Only placed orders can be cancelled.");

        var bookIds = order.Lines.Where(l => l.Format != BookFormat.EBook).Select(l => l.BookId).ToList();
        var books = await db.Books.Where(b => bookIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);
        foreach (var line in order.Lines.Where(l => l.Format != BookFormat.EBook))
        {
            if (books.TryGetValue(line.BookId, out var book)) book.Stock += line.Quantity;
        }

        order.Status = OrderStatus.Cancelled;
        await db.SaveChangesAsync(ct);
        return ToDto(order);
    }

    private static ShippingAddress ToAddress(ShippingAddressDto a) => new()
    {
        FullName = a.FullName.Trim(), Line1 = a.Line1.Trim(), City = a.City.Trim(),
        State = a.State.Trim(), Pin = a.Pin.Trim(), Country = a.Country.Trim()
    };

    public static OrderDto ToDto(Order o) => new(
        o.Id, o.Status.ToString(), o.Total, o.CreatedAt,
        new ShippingAddressDto
        {
            FullName = o.ShippingAddress.FullName, Line1 = o.ShippingAddress.Line1, City = o.ShippingAddress.City,
            State = o.ShippingAddress.State, Pin = o.ShippingAddress.Pin, Country = o.ShippingAddress.Country
        },
        o.Lines.Select(l => new OrderLineDto(l.BookId, l.Title, l.Format.ToString(), l.UnitPrice, l.Quantity, l.UnitPrice * l.Quantity)).ToList());
}
