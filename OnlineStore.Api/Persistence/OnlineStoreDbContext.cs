using Microsoft.EntityFrameworkCore;

namespace OnlineStore.Api.Persistence;

// DbContext - сеанс роботи з базою: відстежує зміни об'єктів і зберігає їх через SaveChangesAsync.
// DbSet<T> - набір записів (таблиця). Контекст реєструється як Scoped: один екземпляр на HTTP-запит.
public sealed class OnlineStoreDbContext(DbContextOptions<OnlineStoreDbContext> options) : DbContext(options)
{
    public DbSet<CustomerRow> Customers => Set<CustomerRow>();
    public DbSet<ProductRow> Products => Set<ProductRow>();
    public DbSet<OrderRow> Orders => Set<OrderRow>();
    public DbSet<OrderLineRow> OrderLines => Set<OrderLineRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CustomerRow>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).IsRequired().HasMaxLength(200);
            entity.Property(c => c.Email).IsRequired().HasMaxLength(200);
        });

        modelBuilder.Entity<ProductRow>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Name).IsRequired().HasMaxLength(200);
        });

        modelBuilder.Entity<OrderRow>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.Property(o => o.Status).IsRequired().HasMaxLength(20);
            entity.HasIndex(o => o.Status);   // прискорює фільтр ?status=...

            // багато замовлень -> один покупець; покупця з замовленнями видалити не можна
            entity.HasOne(o => o.Customer)
                .WithMany()
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            // one-to-many: одне замовлення -> багато позицій; позиції видаляються разом із замовленням
            entity.HasMany(o => o.Lines)
                .WithOne()
                .HasForeignKey(l => l.OrderRowId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderLineRow>(entity =>
        {
            entity.HasKey(l => l.Id);
            entity.Property(l => l.ProductName).IsRequired().HasMaxLength(200);
        });
    }
}
