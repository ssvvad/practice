namespace FinanceTracker.Api.Models;

public sealed class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public long MonthlyBudgetKopecks { get; set; }
    public bool IsActive { get; set; }
    public List<ExpenseItem> ExpenseItems { get; set; } = [];
}

public sealed class ExpenseItem
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public bool IsActive { get; set; }
    public List<Transaction> Transactions { get; set; } = [];
}

public sealed class Transaction
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public long AmountKopecks { get; set; }
    public string Comment { get; set; } = "";
    public int ExpenseItemId { get; set; }
    public ExpenseItem ExpenseItem { get; set; } = null!;
}
