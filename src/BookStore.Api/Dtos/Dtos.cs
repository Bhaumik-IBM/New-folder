using System.ComponentModel.DataAnnotations;
using BookStore.Api.Domain;

namespace BookStore.Api.Dtos;

// ---- Auth ----
public class RegisterRequest
{
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = "";
    [Required, StringLength(128, MinimumLength = 10)] public string Password { get; set; } = "";
}

public class LoginRequest
{
    [Required, StringLength(256)] public string Email { get; set; } = "";
    [Required, StringLength(128)] public string Password { get; set; } = "";
}

public record UserDto(Guid Id, string Email, string Role);
public record TokenResponse(string AccessToken, DateTime ExpiresAt);

// ---- Catalog ----
public class BookQuery
{
    public string? Search { get; set; }
    public string? Category { get; set; }
    public string? Language { get; set; }
    public BookFormat? Format { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    /// <summary>title (default) | price_asc | price_desc | newest</summary>
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class CreateBookRequest
{
    [Required, StringLength(300)] public string Title { get; set; } = "";
    [Required, StringLength(200)] public string Author { get; set; } = "";
    [Required, StringLength(200)] public string Publisher { get; set; } = "";
    [Required, StringLength(20)] public string Isbn { get; set; } = "";
    [Required, StringLength(100)] public string Category { get; set; } = "";
    [Required, StringLength(50)] public string Language { get; set; } = "English";
    [Required] public BookFormat Format { get; set; }
    [Range(0.01, 100000)] public decimal Price { get; set; }
    [Range(0, 1_000_000)] public int Stock { get; set; }
}

public record BookDto(Guid Id, string Title, string Author, string Publisher, string Isbn,
    string Category, string Language, string Format, decimal Price, bool InStock);

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

// ---- Orders ----
public class OrderItemRequest
{
    [Required] public Guid BookId { get; set; }
    [Range(1, 10)] public int Quantity { get; set; }
}

public class ShippingAddressDto
{
    [Required, StringLength(200)] public string FullName { get; set; } = "";
    [Required, StringLength(300)] public string Line1 { get; set; } = "";
    [Required, StringLength(100)] public string City { get; set; } = "";
    [Required, StringLength(100)] public string State { get; set; } = "";
    [Required, StringLength(12)] public string Pin { get; set; } = "";
    [Required, StringLength(100)] public string Country { get; set; } = "";
}

public class PlaceOrderRequest
{
    [Required, MinLength(1), MaxLength(50)] public List<OrderItemRequest> Items { get; set; } = [];
    [Required] public ShippingAddressDto ShippingAddress { get; set; } = new();
}

public record OrderLineDto(Guid BookId, string Title, string Format, decimal UnitPrice, int Quantity, decimal LineTotal);
public record OrderDto(Guid Id, string Status, decimal Total, DateTime CreatedAt,
    ShippingAddressDto ShippingAddress, IReadOnlyList<OrderLineDto> Lines);
