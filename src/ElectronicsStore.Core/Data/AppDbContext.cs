using ElectronicsStore.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace ElectronicsStore.Core.Data;

/// <summary>
/// Контекст доступа к данным (Entity Framework Core, провайдер SQLite).
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(u => u.Login).IsUnique();
            entity.Property(u => u.Login).HasMaxLength(50).IsRequired();
            entity.Property(u => u.FullName).HasMaxLength(150).IsRequired();
            entity.Property(u => u.Email).HasMaxLength(120);
            entity.Property(u => u.Phone).HasMaxLength(30);
            entity.Property(u => u.Address).HasMaxLength(250);
            entity.Property(u => u.PasswordHash).IsRequired();
            entity.Property(u => u.PasswordSalt).IsRequired();
            entity.Ignore(u => u.IsAdmin);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.Property(c => c.Name).HasMaxLength(80).IsRequired();
            entity.Property(c => c.Description).HasMaxLength(400);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.Property(p => p.Name).HasMaxLength(120).IsRequired();
            entity.Property(p => p.Brand).HasMaxLength(60);
            entity.Property(p => p.Model).HasMaxLength(60);
            entity.Property(p => p.Description).HasMaxLength(1000);

            // SQLite не имеет собственного типа для decimal, поэтому значение
            // хранится как REAL с точностью, достаточной для денежных сумм.
            entity.Property(p => p.Price).HasConversion<double>();
            entity.Property(p => p.Price).HasPrecision(12, 2);

            entity.HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(p => p.Name);
            entity.HasIndex(p => p.CategoryId);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.Property(o => o.Number).HasMaxLength(30);
            entity.HasIndex(o => o.Number).IsUnique();
            entity.Property(o => o.Total).HasConversion<double>();
            entity.Property(o => o.Total).HasPrecision(12, 2);
            entity.Property(o => o.DeliveryAddress).HasMaxLength(250).IsRequired();
            entity.Property(o => o.ContactPhone).HasMaxLength(30).IsRequired();
            entity.Property(o => o.Comment).HasMaxLength(500);

            entity.HasOne(o => o.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(o => o.Items)
                .WithOne(i => i.Order)
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.Property(i => i.ProductName).HasMaxLength(120).IsRequired();
            entity.Property(i => i.UnitPrice).HasConversion<double>();
            entity.Property(i => i.UnitPrice).HasPrecision(12, 2);
            entity.Ignore(i => i.Sum);

            entity.HasOne(i => i.Product)
                .WithMany(p => p.OrderItems)
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
