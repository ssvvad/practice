namespace DatabaseCRUD;

// модель товара из таблицы Products
public class Product
{
    public Guid ProductId { get; set; }
    public int CategoryId { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
}

// общий набор операций для обоих способов работы с базой
public interface IProductService
{
    Guid Create(Product product);
    List<Product> Read();
    bool Update(Guid id, decimal price, int stock);
    bool Delete(Guid id);
}
