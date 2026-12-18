using BookStore.Api.Domain;
using BookStore.Api.Dtos;
using BookStore.Api.Services;

namespace BookStore.Tests;

public class OrderServiceTests
{
    private static PlaceOrderRequest Request(params (Guid BookId, int Qty)[] items) => new()
    {
        Items = items.Select(i => new OrderItemRequest { BookId = i.BookId, Quantity = i.Qty }).ToList(),
        ShippingAddress = new ShippingAddressDto
        {
            FullName = "Test User", Line1 = "1 Main St", City = "Pune", State = "MH", Pin = "411001", Country = "India"
        }
    };

    [Fact]
    public async Task Place_ComputesTotalServerSide_SnapshotsPrice_AndDecrementsStock()
    {
        using var db = TestHelpers.NewDb();
        var a = TestHelpers.AddBook(db, "A", price: 100, stock: 5);
        var b = TestHelpers.AddBook(db, "B", price: 50, stock: 3);
        var svc = new OrderService(db);

        var order = await svc.PlaceAsync(Guid.NewGuid(), Request((a.Id, 2), (b.Id, 1)));

        Assert.Equal(250m, order.Total);
        Assert.Equal("Placed", order.Status);
        Assert.Equal(2, order.Lines.Count);
        Assert.Equal(3, db.Books.Single(x => x.Id == a.Id).Stock);
        Assert.Equal(2, db.Books.Single(x => x.Id == b.Id).Stock);
    }

    [Fact]
    public async Task Place_MergesDuplicateLinesForSameBook()
    {
        using var db = TestHelpers.NewDb();
        var a = TestHelpers.AddBook(db, price: 100, stock: 10);

        var order = await new OrderService(db).PlaceAsync(Guid.NewGuid(), Request((a.Id, 2), (a.Id, 3)));

        var line = Assert.Single(order.Lines);
        Assert.Equal(5, line.Quantity);
        Assert.Equal(500m, order.Total);
    }

    [Fact]
    public async Task Place_InsufficientStock_ThrowsAndLeavesStockUnchanged()
    {
        using var db = TestHelpers.NewDb();
        var a = TestHelpers.AddBook(db, stock: 1);

        await Assert.ThrowsAsync<DomainException>(
            () => new OrderService(db).PlaceAsync(Guid.NewGuid(), Request((a.Id, 2))));

        Assert.Equal(1, db.Books.Single().Stock);
        Assert.Empty(db.Orders);
    }

    [Fact]
    public async Task Place_UnknownBook_Throws()
    {
        using var db = TestHelpers.NewDb();

        await Assert.ThrowsAsync<DomainException>(
            () => new OrderService(db).PlaceAsync(Guid.NewGuid(), Request((Guid.NewGuid(), 1))));
    }

    [Fact]
    public async Task Place_EBook_DoesNotConsumeStock()
    {
        using var db = TestHelpers.NewDb();
        var e = TestHelpers.AddBook(db, price: 99, stock: 0, format: BookFormat.EBook);

        var order = await new OrderService(db).PlaceAsync(Guid.NewGuid(), Request((e.Id, 1)));

        Assert.Equal(99m, order.Total);
        Assert.Equal(0, db.Books.Single().Stock);
    }

    [Fact]
    public async Task Cancel_RestoresStock_AndMarksCancelled()
    {
        using var db = TestHelpers.NewDb();
        var a = TestHelpers.AddBook(db, stock: 5);
        var user = Guid.NewGuid();
        var svc = new OrderService(db);
        var placed = await svc.PlaceAsync(user, Request((a.Id, 2)));

        var cancelled = await svc.CancelAsync(user, placed.Id);

        Assert.Equal("Cancelled", cancelled.Status);
        Assert.Equal(5, db.Books.Single().Stock);
    }

    [Fact]
    public async Task Cancel_Twice_Throws()
    {
        using var db = TestHelpers.NewDb();
        var a = TestHelpers.AddBook(db, stock: 5);
        var user = Guid.NewGuid();
        var svc = new OrderService(db);
        var placed = await svc.PlaceAsync(user, Request((a.Id, 1)));
        await svc.CancelAsync(user, placed.Id);

        await Assert.ThrowsAsync<DomainException>(() => svc.CancelAsync(user, placed.Id));
    }

    [Fact]
    public async Task GetAndCancel_OtherUsersOrder_ThrowsNotFound()
    {
        using var db = TestHelpers.NewDb();
        var a = TestHelpers.AddBook(db, stock: 5);
        var svc = new OrderService(db);
        var placed = await svc.PlaceAsync(Guid.NewGuid(), Request((a.Id, 1)));
        var intruder = Guid.NewGuid();

        await Assert.ThrowsAsync<NotFoundException>(() => svc.GetAsync(intruder, placed.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => svc.CancelAsync(intruder, placed.Id));
    }

    [Fact]
    public async Task List_ReturnsOnlyCallersOrders()
    {
        using var db = TestHelpers.NewDb();
        var a = TestHelpers.AddBook(db, stock: 10);
        var svc = new OrderService(db);
        var me = Guid.NewGuid();
        await svc.PlaceAsync(me, Request((a.Id, 1)));
        await svc.PlaceAsync(Guid.NewGuid(), Request((a.Id, 1)));

        var mine = await svc.ListAsync(me);

        Assert.Single(mine);
    }
}
