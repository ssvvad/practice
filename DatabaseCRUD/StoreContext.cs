using Microsoft.EntityFrameworkCore;

namespace DatabaseCRUD;

// контекст для работы с существующей базой ComputerStore
public class StoreContext(string connectionString) : DbContext
{
    public DbSet<Product> Products => Set<Product>();

    // подключает провайдер SQL Server
    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlServer(connectionString);

    // описывает соответствие модели существующей таблице
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var product = modelBuilder.Entity<Product>();
        product.ToTable("Products", "dbo");
        product.HasKey(p => p.ProductId);
        product.Property(p => p.ProductId).ValueGeneratedNever();
        product.Property(p => p.Name).HasMaxLength(150).IsRequired();
        product.Property(p => p.Price).HasPrecision(12, 2);
    }
}
