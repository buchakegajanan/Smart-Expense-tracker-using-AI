using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ExpenseTrackerAPI.Data;
using ExpenseTrackerAPI.DTOs;
using ExpenseTrackerAPI.Models;
using ExpenseTrackerAPI.Services;

namespace ExpenseTrackerAPI.Controllers;

// ── Budgets ───────────────────────────────────────────────────────────────────
[ApiController, Route("api/budgets"), Authorize]
public class BudgetsController(AppDbContext db) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var budgets = await db.Budgets.Include(b => b.Category)
            .Where(b => b.UserId == UserId).ToListAsync();

        var result = new List<BudgetDto>();
        foreach (var b in budgets)
        {
            var start = b.StartDate;
            var end = b.EndDate;
            if (b.Period == "monthly")
            {
                start = new DateOnly(now.Year, now.Month, 1);
                end = start.AddMonths(1).AddDays(-1);
            }

            var spent = await db.Expenses
                .Where(e => e.UserId == UserId && e.ExpenseDate >= start
                    && (end == null || e.ExpenseDate <= end)
                    && (b.CategoryId == null || e.CategoryId == b.CategoryId))
                .SumAsync(e => e.Amount);
            result.Add(new BudgetDto(b.Id, b.Amount, b.CategoryId, b.Category?.Name,
                b.Period, b.StartDate, b.EndDate, b.AlertThreshold,
                spent, b.Amount - spent, b.Amount > 0 ? Math.Round(spent / b.Amount * 100, 1) : 0));
        }
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateBudgetRequest req)
    {
        var budget = new Budget
        {
            UserId = UserId, Amount = req.Amount, CategoryId = req.CategoryId,
            Period = req.Period, StartDate = req.StartDate, EndDate = req.EndDate,
            AlertThreshold = req.AlertThreshold
        };
        db.Budgets.Add(budget);
        await db.SaveChangesAsync();
        return Ok(new { budget.Id, message = "Budget created" });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, CreateBudgetRequest req)
    {
        var b = await db.Budgets.FirstOrDefaultAsync(b => b.Id == id && b.UserId == UserId);
        if (b == null) return NotFound();

        b.Amount = req.Amount;
        b.CategoryId = req.CategoryId;
        b.AlertThreshold = req.AlertThreshold;
        await db.SaveChangesAsync();
        return Ok(new { message = "Budget updated" });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var b = await db.Budgets.FirstOrDefaultAsync(b => b.Id == id && b.UserId == UserId);
        if (b == null) return NotFound();
        db.Budgets.Remove(b);
        await db.SaveChangesAsync();
        return NoContent();
    }
}

// ── Categories ────────────────────────────────────────────────────────────────
[ApiController, Route("api/categories"), Authorize]
public class CategoriesController(AppDbContext db) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var cats = await db.Categories
            .Where(c => c.IsDefault || c.UserId == UserId)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Icon, c.Color, c.IsDefault))
            .ToListAsync();
        return Ok(cats);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CategoryDto req)
    {
        var cat = new Category { Name = req.Name, Icon = req.Icon, Color = req.Color, UserId = UserId, IsDefault = false };
        db.Categories.Add(cat);
        await db.SaveChangesAsync();
        return Ok(new CategoryDto(cat.Id, cat.Name, cat.Icon, cat.Color, cat.IsDefault));
    }
}

// ── Notifications ─────────────────────────────────────────────────────────────
[ApiController, Route("api/notifications"), Authorize]
public class NotificationsController(AppDbContext db) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var notes = await db.Notifications
            .Where(n => n.UserId == UserId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(50)
            .Select(n => new NotificationDto(n.Id, n.Title, n.Message, n.Type, n.IsRead, n.CreatedAt))
            .ToListAsync();
        return Ok(notes);
    }

    [HttpPatch("{id}/read")]
    public async Task<IActionResult> MarkRead(int id)
    {
        var n = await db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == UserId);
        if (n == null) return NotFound();
        n.IsRead = true;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllRead()
    {
        await db.Notifications.Where(n => n.UserId == UserId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        return NoContent();
    }
}

// ── Reports ───────────────────────────────────────────────────────────────────
[ApiController, Route("api/reports"), Authorize]
public class ReportsController(AppDbContext db, IReportService reportService) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("excel")]
    public async Task<IActionResult> Excel([FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
    {
        var expenses = await GetExpenses(from, to);
        var user = await db.Users.FindAsync(UserId);
        var bytes = reportService.GenerateExcel(expenses, user?.Name ?? "User");
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"expenses_{DateTime.Now:yyyyMMdd}.xlsx");
    }

    [HttpGet("pdf")]
    public async Task<IActionResult> Pdf([FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
    {
        var expenses = await GetExpenses(from, to);
        var user = await db.Users.FindAsync(UserId);
        var period = $"{from?.ToString("yyyy-MM-dd") ?? "All"} to {to?.ToString("yyyy-MM-dd") ?? "Now"}";
        var bytes = reportService.GeneratePdf(expenses, user?.Name ?? "User", period);
        return File(bytes, "application/pdf", $"expenses_{DateTime.Now:yyyyMMdd}.pdf");
    }

    private async Task<IEnumerable<ExpenseDto>> GetExpenses(DateOnly? from, DateOnly? to)
    {
        var q = db.Expenses.Include(e => e.Category).Include(e => e.User).Where(e => e.UserId == UserId);
        if (from.HasValue) q = q.Where(e => e.ExpenseDate >= from.Value);
        if (to.HasValue) q = q.Where(e => e.ExpenseDate <= to.Value);
        return await q.OrderByDescending(e => e.ExpenseDate)
            .Select(e => new ExpenseDto(
                e.Id, e.Title, e.Amount, e.Currency, e.ExpenseDate,
                e.Description, e.ReceiptUrl, e.AiCategory, e.AiConfidence,
                e.PaymentMethod, e.IsRecurring, e.TripId,
                e.UserId, e.User.Name,
                e.Category == null ? null : new CategoryDto(e.Category.Id, e.Category.Name, e.Category.Icon, e.Category.Color, e.Category.IsDefault),
                e.CreatedAt))
            .ToListAsync();
    }
}

// ── User Profile ──────────────────────────────────────────────────────────────
[ApiController, Route("api/users"), Authorize]
public class UsersController(AppDbContext db) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var u = await db.Users.FindAsync(UserId);
        if (u == null) return NotFound();
        return Ok(new UserDto(u.Id, u.Name, u.Email, u.AvatarUrl, u.Currency, u.Theme, u.MonthlyBudget, u.CreatedAt));
    }

    [HttpPut("me")]
    public async Task<IActionResult> Update(UpdateProfileRequest req)
    {
        var u = await db.Users.FindAsync(UserId);
        if (u == null) return NotFound();
        u.Name = req.Name;
        u.AvatarUrl = req.AvatarUrl;
        u.Currency = req.Currency;
        u.Theme = req.Theme;
        u.MonthlyBudget = req.MonthlyBudget;
        u.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Ok(new UserDto(u.Id, u.Name, u.Email, u.AvatarUrl, u.Currency, u.Theme, u.MonthlyBudget, u.CreatedAt));
    }
}
