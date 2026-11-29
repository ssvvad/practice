using Microsoft.Data.SqlClient;
using System.Data;

namespace DatabaseCRUD;

public class AdoNetService(string connectionString) : IProductService
{
    // добавляет товар через параметризованный sql-запрос
    public Guid Create(Product product)
    {
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var command = new SqlCommand("INSERT INTO dbo.Products (CategoryId, Name, Price, StockQuantity, IsActive) OUTPUT INSERTED.ProductId VALUES (@category, @name, @price, @stock, @active)", connection);
        command.Parameters.Add("@category", SqlDbType.Int).Value = product.CategoryId;
        command.Parameters.Add("@name", SqlDbType.NVarChar, 150).Value = product.Name;
        AddPrice(command, product.Price);
        command.Parameters.Add("@stock", SqlDbType.Int).Value = product.StockQuantity;
        command.Parameters.Add("@active", SqlDbType.Bit).Value = product.IsActive;
        return (Guid)command.ExecuteScalar()!;
    }

    // получает список товаров через SqlDataReader
    public List<Product> Read()
    {
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var command = new SqlCommand("SELECT ProductId, CategoryId, Name, Price, StockQuantity, CreatedAt, IsActive FROM dbo.Products ORDER BY Name, ProductId", connection);
        using var reader = command.ExecuteReader();
        var products = new List<Product>();
        while (reader.Read())
        {
            products.Add(new Product
            {
                ProductId = reader.GetGuid(0), CategoryId = reader.GetInt32(1),
                Name = reader.GetString(2), Price = reader.GetDecimal(3),
                StockQuantity = reader.GetInt32(4), CreatedAt = reader.GetDateTime(5),
                IsActive = reader.GetBoolean(6)
            });
        }
        return products;
    }

    // изменяет цену и остаток выбранного товара
    public bool Update(Guid id, decimal price, int stock)
    {
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var command = new SqlCommand("UPDATE dbo.Products SET Price = @price, StockQuantity = @stock WHERE ProductId = @id", connection);
        AddPrice(command, price);
        command.Parameters.Add("@stock", SqlDbType.Int).Value = stock;
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        return command.ExecuteNonQuery() > 0;
    }

    // удаляет товар по идентификатору
    public bool Delete(Guid id)
    {
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var command = new SqlCommand("DELETE FROM dbo.Products WHERE ProductId = @id", connection);
        command.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = id;
        return command.ExecuteNonQuery() > 0;
    }

    // задает точность параметра цены в соответствии со схемой базы
    private static void AddPrice(SqlCommand command, decimal price)
    {
        var parameter = command.Parameters.Add("@price", SqlDbType.Decimal);
        parameter.Precision = 12;
        parameter.Scale = 2;
        parameter.Value = price;
    }
}
