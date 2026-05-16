using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ExpenseTrackerAPI.Data;
using ExpenseTrackerAPI.DTOs;
using ExpenseTrackerAPI.Services;

namespace ExpenseTrackerAPI.Controllers;

[ApiController, Route("api/analytics"), Authorize]
public class AnalyticsController(AppDbContext db, IAiService ai) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var now = DateTime.UtcNow;
        var thisMonthStart = new DateOnly(now.Year, now.Month, 1);
        var lastMonthStart = thisMonthStart.AddMonths(-1);
        var lastMonthEnd = thisMonthStart.AddDays(-1);

        var user = await db.Users.FindAsync(UserId);
        var allExpenses = await db.Expenses
            .Include(e => e.Category)
            .Where(e => e.UserId == UserId)
            .ToListAsync();

        var thisMonth = allExpenses.Where(e => e.ExpenseDate >= thisMonthStart).ToList();
        var lastMonth = allExpenses.Where(e => e.ExpenseDate >= lastMonthStart && e.ExpenseDate <= lastMonthEnd).ToList();

        var totalThisMonth = thisMonth.Sum(e => e.Amount);
        var totalLastMonth = lastMonth.Sum(e => e.Amount);
        var budget = await db.Budgets.Where(b => b.UserId == UserId).SumAsync(b => b.Amount);

        // Category breakdown
        var topCategories = thisMonth
            .GroupBy(e => new { 
                Name = e.Category?.Name ?? e.AiCategory ?? "Others", 
                Color = e.Category?.Color ?? "#6366f1", 
                Icon = e.Category?.Icon ?? "help-circle" 
            })
            .Select(g => new CategorySpend(g.Key.Name, g.Key.Color, g.Key.Icon,
                g.Sum(e => e.Amount),
                totalThisMonth > 0 ? Math.Round(g.Sum(e => e.Amount) / totalThisMonth * 100, 1) : 0))
            .OrderByDescending(c => c.Amount)
            .Take(6);

        // Daily trend (last 30 days)
        var thirtyDaysAgo = DateOnly.FromDateTime(now.AddDays(-29));
        var dailyTrend = allExpenses
            .Where(e => e.ExpenseDate >= thirtyDaysAgo)
            .GroupBy(e => e.ExpenseDate)
            .Select(g => new DailySpend(g.Key.ToString("MMM dd"), g.Sum(e => e.Amount)))
            .OrderBy(d => d.Date);

        // Monthly trend (last 6 months)
        var sixMonthsAgo = thisMonthStart.AddMonths(-5);
        var monthlyTrend = allExpenses
            .Where(e => e.ExpenseDate >= sixMonthsAgo)
            .GroupBy(e => new { e.ExpenseDate.Year, e.ExpenseDate.Month })
            .Select(g => new MonthlySpend(
                new DateOnly(g.Key.Year, g.Key.Month, 1).ToString("MMM yyyy"),
                g.Sum(e => e.Amount), null))
            .OrderBy(m => m.Month);

        // Budgets with usage
        var budgets = await GetBudgetsWithUsage(UserId);

        // Notifications
        var notifications = await db.Notifications
            .Where(n => n.UserId == UserId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(5)
            .Select(n => new NotificationDto(n.Id, n.Title, n.Message, n.Type, n.IsRead, n.CreatedAt))
            .ToListAsync();

        var avgDaily = thisMonth.Count > 0
            ? totalThisMonth / Math.Max(1, (now - new DateTime(now.Year, now.Month, 1)).Days + 1)
            : 0;

        return Ok(new DashboardSummary(
            totalThisMonth, totalLastMonth, budget,
            budget > 0 ? Math.Round(totalThisMonth / budget * 100, 1) : 0,
            thisMonth.Count, Math.Round(avgDaily, 2),
            topCategories, dailyTrend, monthlyTrend, budgets, notifications));
    }

    [HttpGet("predict")]
    public async Task<IActionResult> Predict()
    {
        var history = await db.Expenses
            .Include(e => e.Category)
            .Where(e => e.UserId == UserId && e.ExpenseDate >= DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-6)))
            .Select(e => new
            {
                Month = e.ExpenseDate.ToString("yyyy-MM"),
                e.Amount,
                Category = e.Category != null ? e.Category.Name : (e.AiCategory ?? "Others")
            })
            .ToListAsync();

        var tuples = history.Select(h => (h.Month, h.Amount, h.Category));
        return Ok(ai.PredictNextMonth(tuples));
    }

    [HttpGet("category-breakdown")]
    public async Task<IActionResult> CategoryBreakdown([FromQuery] int months = 1)
    {
        var from = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-months));
        var data = await db.Expenses
            .Include(e => e.Category)
            .Where(e => e.UserId == UserId && e.ExpenseDate >= from)
            .Select(e => new { 
                Name = e.Category != null ? e.Category.Name : "Others", 
                Color = e.Category != null ? e.Category.Color : "#6366f1", 
                Icon = e.Category != null ? e.Category.Icon : "help-circle",
                e.Amount 
            })
            .GroupBy(x => new { x.Name, x.Color, x.Icon })
            .Select(g => new { g.Key.Name, g.Key.Color, g.Key.Icon, Total = g.Sum(x => x.Amount) })
            .OrderByDescending(x => x.Total)
            .ToListAsync();

        var total = data.Sum(d => d.Total);
        return Ok(data.Select(d => new CategorySpend(d.Name, d.Color, d.Icon, d.Total,
            total > 0 ? Math.Round(d.Total / total * 100, 1) : 0)));
    }

    private async Task<IEnumerable<BudgetDto>> GetBudgetsWithUsage(int userId)
    {
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var budgets = await db.Budgets
            .Include(b => b.Category)
            .Where(b => b.UserId == userId && b.StartDate <= now && (b.EndDate == null || b.EndDate >= now))
            .ToListAsync();

        var result = new List<BudgetDto>();
        foreach (var b in budgets)
        {
            var spent = await db.Expenses
                .Where(e => e.UserId == userId
                    && e.ExpenseDate >= b.StartDate
                    && (b.EndDate == null || e.ExpenseDate <= b.EndDate)
                    && (b.CategoryId == null || e.CategoryId == b.CategoryId))
                .SumAsync(e => e.Amount);

            var remaining = b.Amount - spent;
            var pct = b.Amount > 0 ? Math.Round(spent / b.Amount * 100, 1) : 0;
            result.Add(new BudgetDto(b.Id, b.Amount, b.CategoryId, b.Category?.Name,
                b.Period, b.StartDate, b.EndDate, b.AlertThreshold, spent, remaining, pct));
        }
        return result;
    }
}
