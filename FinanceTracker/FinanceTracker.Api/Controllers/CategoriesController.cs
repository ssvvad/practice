using FinanceTracker.Api.Data;
using FinanceTracker.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Controllers;

[ApiController]
[Route("api/categories")]
[Produces("application/json")]
public sealed class CategoriesController(FinanceDbContext db) : ControllerBase
{
    /// <summary>Получить все категории расходов.</summary>
    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetAll() =>
        (await db.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync()).Select(Projections.CategoryDto).ToList();

    /// <summary>Получить категорию по идентификатору.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(404)]
    public async Task<ActionResult<CategoryDto>> Get(int id)
    {
        var entity = await db.Categories.FindAsync(id);
        if (entity is null) return NotFound();
        return Projections.CategoryDto(entity);
    }

    /// <summary>Создать категорию; бюджет указывается в рублях.</summary>
    [HttpPost]
    [ProducesResponseType(201)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<CategoryDto>> Create(CategoryInput input)
    {
        if (!FinanceRules.HasValidPrecision(input.MonthlyBudget)) return Problem(statusCode: 400, detail: "Не более двух знаков после запятой.");
        var entity = new Category { Name = input.Name.Trim(), MonthlyBudgetKopecks = FinanceRules.ToKopecks(input.MonthlyBudget), IsActive = input.IsActive };
        db.Categories.Add(entity);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = entity.Id }, Projections.CategoryDto(entity));
    }

    /// <summary>Изменить название, бюджет и активность категории.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<CategoryDto>> Update(int id, CategoryInput input)
    {
        var entity = await db.Categories.FindAsync(id);
        if (entity is null) return NotFound();
        if (!FinanceRules.HasValidPrecision(input.MonthlyBudget)) return Problem(statusCode: 400, detail: "Не более двух знаков после запятой.");
        entity.Name = input.Name.Trim(); entity.MonthlyBudgetKopecks = FinanceRules.ToKopecks(input.MonthlyBudget); entity.IsActive = input.IsActive;
        await db.SaveChangesAsync();
        return Projections.CategoryDto(entity);
    }

    /// <summary>Удалить категорию, если у неё нет связанных статей.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await db.Categories.FindAsync(id);
        if (entity is null) return NotFound();
        if (await db.ExpenseItems.AnyAsync(x => x.CategoryId == id)) return Problem(statusCode: 409, detail: "Сначала удалите или перенесите связанные статьи либо деактивируйте категорию.");
        db.Categories.Remove(entity);
        try { await db.SaveChangesAsync(); } catch (DbUpdateException) { return Problem(statusCode: 409, detail: "Категория используется."); }
        return NoContent();
    }

    /// <summary>Месячный бюджет и фактические расходы по активным категориям (yyyy-MM).</summary>
    [HttpGet("budget")]
    [ProducesResponseType(400)]
    public async Task<ActionResult<BudgetSummary>> Budget([FromQuery] string month)
    {
        if (!FinanceRules.TryMonth(month, out var start)) return Problem(statusCode: 400, detail: "Месяц в формате yyyy-MM.");
        var end = FinanceRules.LastDay(start);
        var categories = await db.Categories.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        var spent = await db.Transactions.Where(x => x.Date >= start && x.Date <= end)
            .GroupBy(x => x.ExpenseItem.CategoryId).Select(g => new { CategoryId = g.Key, Total = g.Sum(x => x.AmountKopecks) }).ToDictionaryAsync(x => x.CategoryId, x => x.Total);
        var rows = categories.Select(x => {
            var budget = FinanceRules.ToRubles(x.MonthlyBudgetKopecks);
            var actual = FinanceRules.ToRubles(spent.GetValueOrDefault(x.Id));
            return new BudgetRow(x.Id, x.Name, budget, actual, budget - actual);
        }).ToList();
        return new BudgetSummary(month, rows.Sum(x => x.Budget), rows.Sum(x => x.Spent), rows.Sum(x => x.Remaining), rows);
    }
}
