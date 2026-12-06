using FinanceTracker.Api.Data;
using FinanceTracker.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Controllers;

[ApiController]
[Route("api/transactions")]
[Produces("application/json")]
public sealed class TransactionsController(FinanceDbContext db) : ControllerBase
{
    private IQueryable<Transaction> Details() => db.Transactions.Include(x => x.ExpenseItem).ThenInclude(x => x.Category);

    /// <summary>Получить транзакции за всё время, день (date=yyyy-MM-dd) или месяц (month=yyyy-MM).</summary>
    [HttpGet]
    [ProducesResponseType(400)]
    public async Task<ActionResult<List<TransactionDto>>> GetAll([FromQuery] string? date, [FromQuery] string? month)
    {
        if (date is not null && month is not null) return Problem(statusCode: 400, detail: "Выберите только дату или только месяц.");
        var query = Details().AsNoTracking();
        if (date is not null)
        {
            if (!FinanceRules.TryDay(date, out var day)) return Problem(statusCode: 400, detail: "Дата в формате yyyy-MM-dd.");
            query = query.Where(x => x.Date == day);
        }
        if (month is not null)
        {
            if (!FinanceRules.TryMonth(month, out var start)) return Problem(statusCode: 400, detail: "Месяц в формате yyyy-MM.");
            var end = FinanceRules.LastDay(start);
            query = query.Where(x => x.Date >= start && x.Date <= end);
        }
        return (await query.OrderByDescending(x => x.Date).ThenByDescending(x => x.Id).ToListAsync()).Select(Projections.TransactionDto).ToList();
    }

    /// <summary>Получить транзакцию по идентификатору.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(404)]
    public async Task<ActionResult<TransactionDto>> Get(int id)
    {
        var entity = await Details().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (entity is null) return NotFound();
        return Projections.TransactionDto(entity);
    }

    /// <summary>Создать транзакцию по активной статье; суточный лимит — 1 000 000 ₽.</summary>
    [HttpPost]
    [ProducesResponseType(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<ActionResult<TransactionDto>> Create(TransactionInput input)
    {
        if (!FinanceRules.HasValidPrecision(input.Amount)) return Problem(statusCode: 400, detail: "Не более двух знаков после запятой.");
        var date = input.Date!.Value;
        var amount = FinanceRules.ToKopecks(input.Amount);
        // SQLite начинает недеферированную транзакцию: проверка суммы и запись атомарны.
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var item = await db.ExpenseItems.Include(x => x.Category).SingleOrDefaultAsync(x => x.Id == input.ExpenseItemId);
        if (item is null || !item.IsActive) return Problem(statusCode: 400, detail: "Выберите существующую активную статью.");
        if (await DailyTotal(date) + amount > FinanceRules.DailyLimit) return Problem(statusCode: 409, detail: "Суточный лимит 1 000 000 ₽ будет превышен.");
        var entity = new Transaction { Date = date, AmountKopecks = amount, Comment = (input.Comment ?? "").Trim(), ExpenseItem = item };
        db.Transactions.Add(entity);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return CreatedAtAction(nameof(Get), new { id = entity.Id }, Projections.TransactionDto(entity));
    }

    /// <summary>Изменить транзакцию. Если её статья неактивна, менять статью запрещено.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<ActionResult<TransactionDto>> Update(int id, TransactionInput input)
    {
        if (!FinanceRules.HasValidPrecision(input.Amount)) return Problem(statusCode: 400, detail: "Не более двух знаков после запятой.");
        var date = input.Date!.Value;
        var amount = FinanceRules.ToKopecks(input.Amount);
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var entity = await Details().SingleOrDefaultAsync(x => x.Id == id);
        if (entity is null) return NotFound();
        if (entity.ExpenseItemId != input.ExpenseItemId)
        {
            if (!entity.ExpenseItem.IsActive) return Problem(statusCode: 409, detail: "Исходная статья неактивна: изменение статьи запрещено.");
            var item = await db.ExpenseItems.Include(x => x.Category).SingleOrDefaultAsync(x => x.Id == input.ExpenseItemId);
            if (item is null || !item.IsActive) return Problem(statusCode: 400, detail: "Выберите существующую активную статью.");
            entity.ExpenseItem = item;
            entity.ExpenseItemId = item.Id;
        }
        if (await DailyTotal(date, id) + amount > FinanceRules.DailyLimit) return Problem(statusCode: 409, detail: "Суточный лимит 1 000 000 ₽ будет превышен.");
        entity.Date = date; entity.AmountKopecks = amount; entity.Comment = (input.Comment ?? "").Trim();
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Projections.TransactionDto(entity);
    }

    /// <summary>Удалить транзакцию.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await db.Transactions.FindAsync(id);
        if (entity is null) return NotFound();
        db.Transactions.Remove(entity);
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Сумма за день и цвет стикера: green, yellow или red.</summary>
    [HttpGet("day-summary")]
    [ProducesResponseType(400)]
    public async Task<ActionResult<DaySummary>> Summary([FromQuery] string date)
    {
        if (!FinanceRules.TryDay(date, out var day)) return Problem(statusCode: 400, detail: "Дата в формате yyyy-MM-dd.");
        return FinanceRules.Summarize(day, await DailyTotal(day));
    }

    private Task<long> DailyTotal(DateOnly date, int? excludeId = null)
    {
        var query = db.Transactions.Where(x => x.Date == date);
        if (excludeId is int id) query = query.Where(x => x.Id != id);
        return query.SumAsync(x => x.AmountKopecks);
    }
}
