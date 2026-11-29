using System.Text;
using DatabaseCRUD;
using Microsoft.Extensions.Configuration;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

Console.OutputEncoding = Encoding.UTF8;
// чтение строки подключения из конфигурационного файла
var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false)
    .Build();
var connectionString = configuration.GetConnectionString("ComputerStore")
    ?? throw new InvalidOperationException("Не указана строка подключения");

while (true)
{
    Console.WriteLine("\n1 — ADO.NET | 2 — Entity Framework | 0 — выход");
    var mode = Console.ReadLine();
    if (mode is null or "0") break;
    IProductService service;
    if (mode == "1") service = new AdoNetService(connectionString);
    else if (mode == "2") service = new EntityFrameworkService(connectionString);
    else continue;

    // выбор операции crud для выбранного способа подключения
    while (true)
    {
        Console.WriteLine("\n1 — добавить | 2 — список | 3 — изменить | 4 — удалить | 0 — назад");
        var operation = Console.ReadLine();
        if (operation is null or "0") break;
        try
        {
            switch (operation)
            {
                case "1":
                    var name = Ask("Название товара");
                    if (name.Length > 150) throw new FormatException("Название слишком длинное");
                    var product = new Product
                    {
                        Name = name, CategoryId = ReadInt("Категория (1–4)", 1),
                        Price = ReadPrice(), StockQuantity = ReadInt("Количество", 0), IsActive = true
                    };
                    Console.WriteLine($"Добавлен товар: {service.Create(product)}");
                    break;
                case "2":
                    foreach (var p in service.Read())
                        Console.WriteLine($"{p.ProductId} | {p.Name} | категория {p.CategoryId} | {p.Price:F2} руб. | остаток {p.StockQuantity} | активен: {p.IsActive}");
                    break;
                case "3":
                    var updateId = Guid.Parse(Ask("GUID товара"));
                    Console.WriteLine(service.Update(updateId, ReadPrice(), ReadInt("Количество", 0)) ? "Товар изменен" : "Товар не найден");
                    break;
                case "4":
                    var deleteId = Guid.Parse(Ask("GUID товара"));
                    if (Ask("Подтвердить удаление (да/нет)") == "да")
                        Console.WriteLine(service.Delete(deleteId) ? "Товар удален" : "Товар не найден");
                    break;
                default:
                    Console.WriteLine("Неизвестная команда");
                    break;
            }
        }
        catch (Exception ex) when (ex is SqlException or DbUpdateException or FormatException or OverflowException or InvalidOperationException)
        {
            Console.WriteLine($"Ошибка: {ex.GetBaseException().Message}");
        }
    }
}

// получает непустое значение от пользователя
static string Ask(string prompt)
{
    Console.Write($"{prompt}: ");
    var value = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(value)) throw new FormatException("Пустое значение");
    return value.Trim();
}

// проверяет целочисленный ввод
static int ReadInt(string prompt, int minimum)
{
    if (!int.TryParse(Ask(prompt), out var value) || value < minimum)
        throw new FormatException("Некорректное целое число");
    return value;
}

// проверяет цену с учетом ограничений decimal(12,2)
static decimal ReadPrice()
{
    if (!decimal.TryParse(Ask("Цена"), out var price) || price < 0 || price > 9999999999.99m || decimal.Round(price, 2) != price)
        throw new FormatException("Некорректная цена");
    return price;
}
