using Microsoft.EntityFrameworkCore;

namespace DatabaseCRUD;

public class EntityFrameworkService(string connectionString) : IProductService
{
    // добавляет новый объект через Entity Framework
    public Guid Create(Product product)
    {
        using var context = new StoreContext(connectionString);
        product.ProductId = Guid.NewGuid();
        product.CreatedAt = DateTime.Now;
        context.Products.Add(product);
        context.SaveChanges();
        return product.ProductId;
    }

    // получает товары с помощью LINQ без отслеживания изменений
    public List<Product> Read()
    {
        using var context = new StoreContext(connectionString);
        return context.Products.AsNoTracking().OrderBy(p => p.Name).ThenBy(p => p.ProductId).ToList();
    }

    // находит товар и сохраняет измененные поля
    public bool Update(Guid id, decimal price, int stock)
    {
        using var context = new StoreContext(connectionString);
        var product = context.Products.Find(id);
        if (product is null) return false;
        product.Price = price;
        product.StockQuantity = stock;
        context.SaveChanges();
        return true;
    }

    // удаляет найденный объект из базы
    public bool Delete(Guid id)
    {
        using var context = new StoreContext(connectionString);
        var product = context.Products.Find(id);
        if (product is null) return false;
        context.Products.Remove(product);
        context.SaveChanges();
        return true;
    }
}
