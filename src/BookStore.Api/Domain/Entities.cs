namespace BookStore.Api.Domain;

public enum BookFormat { Paperback, Hardcover, EBook }

public enum OrderStatus { Placed, Cancelled }

public static class Roles
{
    public const string Customer = "Customer";
    public const string Admin = "Admin";
}

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Roles.Customer;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Book
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string Publisher { get; set; } = "";
    public string Isbn { get; set; } = "";
    public string Category { get; set; } = "";
    public string Language { get; set; } = "English";
    public BookFormat Format { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ShippingAddress
{
    public string FullName { get; set; } = "";
    public string Line1 { get; set; } = "";
    public string City { get; set; } = "";
    public string State { get; set; } = "";
    public string Pin { get; set; } = "";
    public string Country { get; set; } = "";
}

public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Placed;
    public decimal Total { get; set; }
    public ShippingAddress ShippingAddress { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<OrderLine> Lines { get; set; } = [];
}

public class OrderLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public Guid BookId { get; set; }
    // Snapshots: later catalog changes must not alter placed orders.
    public string Title { get; set; } = "";
    public BookFormat Format { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
}
