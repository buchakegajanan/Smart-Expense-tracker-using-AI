using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ExpenseTrackerAPI.Data;
using ExpenseTrackerAPI.DTOs;
using ExpenseTrackerAPI.Models;
using ExpenseTrackerAPI.Services;

namespace ExpenseTrackerAPI.Controllers;

[ApiController, Route("api/expenses"), Authorize]
public class ExpensesController(AppDbContext db, IAiService ai) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ExpenseFilterRequest filter)
    {
        var q = db.Expenses
            .Include(e => e.Category)
            .Include(e => e.User)
            .Where(e => e.UserId == UserId)
            .AsQueryable();

        if (filter.From.HasValue) q = q.Where(e => e.ExpenseDate >= filter.From.Value);
        if (filter.To.HasValue) q = q.Where(e => e.ExpenseDate <= filter.To.Value);
        if (filter.CategoryId.HasValue) q = q.Where(e => e.CategoryId == filter.CategoryId.Value);
        if (filter.TripId.HasValue) q = q.Where(e => e.TripId == filter.TripId.Value);
        if (!string.IsNullOrEmpty(filter.PaymentMethod)) q = q.Where(e => e.PaymentMethod == filter.PaymentMethod);
        if (filter.MinAmount.HasValue) q = q.Where(e => e.Amount >= filter.MinAmount.Value);
        if (filter.MaxAmount.HasValue) q = q.Where(e => e.Amount <= filter.MaxAmount.Value);

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(e => e.ExpenseDate)
            .ThenByDescending(e => e.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(e => ToDto(e))
            .ToListAsync();

        return Ok(new PagedResult<ExpenseDto>(items, total, filter.Page, filter.PageSize));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(int id)
    {
        var e = await db.Expenses
            .Include(e => e.Category)
            .Include(e => e.User)
            .FirstOrDefaultAsync(e => e.Id == id && e.UserId == UserId);
        return e == null ? NotFound() : Ok(ToDto(e));
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateExpenseRequest req)
    {
        var aiResult = ai.CategorizeExpense(req.Title, req.Description, req.Amount);
        var expense = new Expense
        {
            UserId = UserId,
            Title = req.Title,
            Amount = req.Amount,
            Currency = req.Currency,
            ExpenseDate = req.ExpenseDate,
            CategoryId = req.CategoryId ?? aiResult.CategoryId,
            Description = req.Description,
            ReceiptUrl = req.ReceiptUrl,
            PaymentMethod = req.PaymentMethod,
            IsRecurring = req.IsRecurring,
            RecurringInterval = req.RecurringInterval,
            TripId = req.TripId,
            AiCategory = aiResult.Category,
            AiConfidence = (decimal)aiResult.Confidence
        };
        db.Expenses.Add(expense);
        await db.SaveChangesAsync();
        await CheckBudgetAlerts(UserId, expense.CategoryId);

        await db.Entry(expense).Reference(e => e.Category).LoadAsync();
        await db.Entry(expense).Reference(e => e.User).LoadAsync();
        return CreatedAtAction(nameof(Get), new { id = expense.Id }, ToDto(expense));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, UpdateExpenseRequest req)
    {
        var expense = await db.Expenses.FirstOrDefaultAsync(e => e.Id == id && e.UserId == UserId);
        if (expense == null) return NotFound();

        expense.Title = req.Title;
        expense.Amount = req.Amount;
        expense.Currency = req.Currency;
        expense.ExpenseDate = req.ExpenseDate;
        expense.CategoryId = req.CategoryId;
        expense.Description = req.Description;
        expense.PaymentMethod = req.PaymentMethod;

        await db.SaveChangesAsync();
        await db.Entry(expense).Reference(e => e.Category).LoadAsync();
        await db.Entry(expense).Reference(e => e.User).LoadAsync();
        return Ok(ToDto(expense));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var expense = await db.Expenses.FirstOrDefaultAsync(e => e.Id == id && e.UserId == UserId);
        if (expense == null) return NotFound();
        db.Expenses.Remove(expense);
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("categorize")]
    public IActionResult Categorize(AiCategorizeRequest req) =>
        Ok(ai.CategorizeExpense(req.Title, req.Description, req.Amount));

    private async Task CheckBudgetAlerts(int userId, int? categoryId)
    {
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var budgets = await db.Budgets
            .Where(b => b.UserId == userId && b.StartDate <= now && (b.EndDate == null || b.EndDate >= now))
            .ToListAsync();

        foreach (var budget in budgets)
        {
            if (budget.CategoryId.HasValue && budget.CategoryId != categoryId) continue;

            var spent = await db.Expenses
                .Where(e => e.UserId == userId
                    && e.ExpenseDate >= budget.StartDate
                    && (budget.EndDate == null || e.ExpenseDate <= budget.EndDate)
                    && (budget.CategoryId == null || e.CategoryId == budget.CategoryId))
                .SumAsync(e => e.Amount);

            var pct = budget.Amount > 0 ? spent / budget.Amount * 100 : 0;
            if (pct >= budget.AlertThreshold)
            {
                var exists = await db.Notifications.AnyAsync(n =>
                    n.UserId == userId && n.Type == "budget_alert" &&
                    n.CreatedAt >= DateTime.UtcNow.AddHours(-6));
                if (!exists)
                {
                    db.Notifications.Add(new Notification
                    {
                        UserId = userId,
                        Title = "Budget Alert ⚠️",
                        Message = $"You've used {pct:F0}% of your budget!",
                        Type = "budget_alert"
                    });
                    await db.SaveChangesAsync();
                }
            }
        }
    }

    private static ExpenseDto ToDto(Expense e) => new(
        e.Id, e.Title, e.Amount, e.Currency, e.ExpenseDate,
        e.Description, e.ReceiptUrl, e.AiCategory, e.AiConfidence,
        e.PaymentMethod, e.IsRecurring, e.TripId,
        e.UserId, e.User?.Name ?? "Unknown",
        e.Category == null ? null : new CategoryDto(e.Category.Id, e.Category.Name, e.Category.Icon, e.Category.Color, e.Category.IsDefault),
        e.CreatedAt);
}
