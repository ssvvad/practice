using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Linq.Expressions;

namespace FinanceTracker.Api.Models;

public sealed record CategoryInput(
    [Required, StringLength(120), RegularExpression(@"[^\r\n]+" )] string Name,
    [Range(typeof(decimal), "0", "1000000000", ParseLimitsInInvariantCulture = true)] decimal MonthlyBudget,
    bool IsActive = true);

public sealed record ExpenseItemInput(
    [Required, StringLength(120), RegularExpression(@"[^\r\n]+" )] string Name,
    [Range(1, int.MaxValue)] int CategoryId,
    bool IsActive = true);

public sealed record TransactionInput(
    [Required] DateOnly? Date,
    [Range(typeof(decimal), "0.01", "1000000", ParseLimitsInInvariantCulture = true)] decimal Amount,
    [StringLength(250), RegularExpression(@"[^\r\n]*")] string? Comment,
    [Range(1, int.MaxValue)] int ExpenseItemId);

public sealed record CategoryDto(int Id, string Name, decimal MonthlyBudget, bool IsActive);
public sealed record ExpenseItemDto(int Id, string Name, int CategoryId, string CategoryName, bool IsActive);
public sealed record TransactionDto(int Id, DateOnly Date, decimal Amount, string Comment,
    int ExpenseItemId, string ExpenseItemName, bool ExpenseItemIsActive, int CategoryId, string CategoryName);
public sealed record DaySummary(DateOnly Date, decimal Total, string Color, string Label);
public sealed record BudgetRow(int CategoryId, string Name, decimal Budget, decimal Spent, decimal Remaining);
public sealed record BudgetSummary(string Month, decimal Budget, decimal Spent, decimal Remaining, List<BudgetRow> Categories);

public static class FinanceRules
{
    public const long DailyLimit = 100_000_000; // копейки
    public static bool HasValidPrecision(decimal amount) => decimal.Round(amount, 2) == amount;
    public static long ToKopecks(decimal amount) => decimal.ToInt64(amount * 100);
    public static decimal ToRubles(long amount) => amount / 100m;
    public static bool TryDay(string? text, out DateOnly date) => DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    public static bool TryMonth(string? text, out DateOnly start) => TryDay(text + "-01", out start);
    public static DateOnly LastDay(DateOnly start) => new(start.Year, start.Month, DateTime.DaysInMonth(start.Year, start.Month));
    public static DaySummary Summarize(DateOnly day, long amount) => amount switch
    {
        < 50_000 => new(day, ToRubles(amount), "green", "Экономный день"),
        <= 200_000 => new(day, ToRubles(amount), "yellow", "Обычные траты"),
        _ => new(day, ToRubles(amount), "red", "Затратный день")
    };
}

public static class Projections
{
    public static CategoryDto CategoryDto(Category x) => new(x.Id, x.Name, FinanceRules.ToRubles(x.MonthlyBudgetKopecks), x.IsActive);
    public static readonly Expression<Func<ExpenseItem, ExpenseItemDto>> Item = x => new(x.Id, x.Name, x.CategoryId, x.Category.Name, x.IsActive);
    public static TransactionDto TransactionDto(Transaction x) => new(x.Id, x.Date, FinanceRules.ToRubles(x.AmountKopecks), x.Comment,
        x.ExpenseItemId, x.ExpenseItem.Name, x.ExpenseItem.IsActive, x.ExpenseItem.CategoryId, x.ExpenseItem.Category.Name);
}
