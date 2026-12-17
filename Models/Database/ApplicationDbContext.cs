using LeafLine.Models;
using LeafLine.Models.Database;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LeafLine.Models.Database;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Delivery> Deliveries => Set<Delivery>();
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<DeliveryCity> DeliveryCities => Set<DeliveryCity>();
    public DbSet<OrderStatusChange> OrderStatusChanges => Set<OrderStatusChange>();
    public DbSet<StoreContact> StoreContacts => Set<StoreContact>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Cart>().HasIndex(c => c.UserId).IsUnique();
        builder.Entity<CartItem>().HasIndex(i => new { i.CartId, i.ProductId }).IsUnique();
        builder.Entity<DeliveryCity>().HasIndex(c => c.Name).IsUnique();
        builder.Entity<Order>().HasIndex(o => o.OrderNumber).IsUnique();
    }
}
