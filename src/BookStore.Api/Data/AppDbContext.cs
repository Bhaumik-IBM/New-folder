using BookStore.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.Property(x => x.Email).HasMaxLength(256);
            e.HasIndex(x => x.Email).IsUnique();
        });

        b.Entity<Book>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(300);
            e.Property(x => x.Isbn).HasMaxLength(20);
            e.Property(x => x.Price).HasPrecision(12, 2);
            e.Property(x => x.Format).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(x => x.Isbn).IsUnique();
            e.HasIndex(x => x.Category);
        });

        b.Entity<Order>(e =>
        {
            e.Property(x => x.Total).HasPrecision(12, 2);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.OwnsOne(x => x.ShippingAddress);
            e.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.OrderId);
            e.HasIndex(x => x.UserId);
        });

        b.Entity<OrderLine>(e =>
        {
            e.Property(x => x.UnitPrice).HasPrecision(12, 2);
            e.Property(x => x.Format).HasConversion<string>().HasMaxLength(20);
        });
    }
}
