using FinanceTracker.Api.Data;
using FinanceTracker.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Controllers;

[ApiController]
[Route("api/expense-items")]
[Produces("application/json")]
public sealed class ExpenseItemsController(FinanceDbContext db) : ControllerBase
{
    /// <summary>Получить статьи; activeOnly=true оставляет только активные.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ExpenseItemDto>>> GetAll([FromQuery] bool activeOnly = false) =>
        await db.ExpenseItems.AsNoTracking().Where(x => !activeOnly || x.IsActive).OrderBy(x => x.Name).Select(Projections.Item).ToListAsync();

    /// <summary>Получить статью по идентификатору.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(404)]
    public async Task<ActionResult<ExpenseItemDto>> Get(int id)
    {
        var item = await db.ExpenseItems.AsNoTracking().Where(x => x.Id == id).Select(Projections.Item).SingleOrDefaultAsync();
        if (item is null) return NotFound();
        return item;
    }

    /// <summary>Создать статью в существующей категории.</summary>
    [HttpPost]
    [ProducesResponseType(201)]
    [ProducesResponseType(400)]
    public async Task<ActionResult<ExpenseItemDto>> Create(ExpenseItemInput input)
    {
        var category = await db.Categories.FindAsync(input.CategoryId);
        if (category is null) return Problem(statusCode: 400, detail: "Категория не найдена.");
        var item = new ExpenseItem { Name = input.Name.Trim(), CategoryId = input.CategoryId, IsActive = input.IsActive };
        db.ExpenseItems.Add(item);
        try { await db.SaveChangesAsync(); } catch (DbUpdateException) { return Problem(statusCode: 409, detail: "Не удалось сохранить статью."); }
        return CreatedAtAction(nameof(Get), new { id = item.Id }, new ExpenseItemDto(item.Id, item.Name, item.CategoryId, category.Name, item.IsActive));
    }

    /// <summary>Изменить статью, её категорию и активность.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<ExpenseItemDto>> Update(int id, ExpenseItemInput input)
    {
        var item = await db.ExpenseItems.FindAsync(id);
        if (item is null) return NotFound();
        var category = await db.Categories.FindAsync(input.CategoryId);
        if (category is null) return Problem(statusCode: 400, detail: "Категория не найдена.");
        item.Name = input.Name.Trim(); item.CategoryId = input.CategoryId; item.IsActive = input.IsActive;
        try { await db.SaveChangesAsync(); } catch (DbUpdateException) { return Problem(statusCode: 409, detail: "Не удалось сохранить статью."); }
        return new ExpenseItemDto(item.Id, item.Name, item.CategoryId, category.Name, item.IsActive);
    }

    /// <summary>Удалить статью, если по ней нет транзакций.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.ExpenseItems.FindAsync(id);
        if (item is null) return NotFound();
        if (await db.Transactions.AnyAsync(x => x.ExpenseItemId == id)) return Problem(statusCode: 409, detail: "У статьи есть транзакции. Вместо удаления деактивируйте статью.");
        db.ExpenseItems.Remove(item);
        try { await db.SaveChangesAsync(); } catch (DbUpdateException) { return Problem(statusCode: 409, detail: "Статья используется."); }
        return NoContent();
    }
}
