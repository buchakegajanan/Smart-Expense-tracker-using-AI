using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ExpenseTrackerAPI.Data;
using ExpenseTrackerAPI.DTOs;
using ExpenseTrackerAPI.Models;

namespace ExpenseTrackerAPI.Controllers;

[ApiController, Route("api/trips"), Authorize]
public class TripsController(AppDbContext db) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var trips = await db.Trips
            .Where(t => t.CreatedBy == UserId || t.Members.Any(m => m.UserId == UserId))
            .Select(t => new TripDto(
                t.Id, t.Name, t.Description, t.Destination,
                t.StartDate, t.EndDate, t.TotalBudget, t.Currency, t.Status,
                t.Members.Count,
                t.Expenses.Sum(e => e.Amount),
                t.CreatedAt))
            .ToListAsync();
        return Ok(trips);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(int id)
    {
        var trip = await db.Trips
            .Include(t => t.Members).ThenInclude(m => m.User)
            .Include(t => t.Expenses).ThenInclude(e => e.Category)
            .Include(t => t.Expenses).ThenInclude(e => e.User)
            .Include(t => t.Settlements).ThenInclude(s => s.Payer)
            .Include(t => t.Settlements).ThenInclude(s => s.Payee)
            .FirstOrDefaultAsync(t => t.Id == id &&
                (t.CreatedBy == UserId || t.Members.Any(m => m.UserId == UserId)));

        if (trip == null) return NotFound();

        var totalSpent = trip.Expenses.Sum(e => e.Amount);
        var memberCount = trip.Members.Count;
        var sharePerPerson = memberCount > 0 ? totalSpent / memberCount : 0;

        var members = trip.Members.Select(m =>
        {
            var paid = trip.Expenses.Where(e => e.UserId == m.UserId).Sum(e => e.Amount);
            return new TripMemberDto(m.UserId, m.User.Name, m.User.AvatarUrl,
                m.Role, paid, sharePerPerson, paid - sharePerPerson);
        });

        var expenses = trip.Expenses.Select(e => new ExpenseDto(
            e.Id, e.Title, e.Amount, e.Currency, e.ExpenseDate,
            e.Description, e.ReceiptUrl, e.AiCategory, e.AiConfidence,
            e.PaymentMethod, e.IsRecurring, e.TripId,
            e.UserId, e.User?.Name ?? "Unknown",
            e.Category == null ? null : new CategoryDto(e.Category.Id, e.Category.Name, e.Category.Icon, e.Category.Color, e.Category.IsDefault),
            e.CreatedAt));

        var settlements = trip.Settlements.Select(s => new SettlementDto(
            s.Id, s.PayerId, s.Payer.Name, s.PayeeId, s.Payee.Name,
            s.Amount, s.Currency, s.Status, s.CreatedAt));

        var tripDto = new TripDto(trip.Id, trip.Name, trip.Description, trip.Destination,
            trip.StartDate, trip.EndDate, trip.TotalBudget, trip.Currency, trip.Status,
            memberCount, totalSpent, trip.CreatedAt);

        return Ok(new TripDetailDto(tripDto, members, expenses, settlements));
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateTripRequest req)
    {
        var trip = new Trip
        {
            Name = req.Name, Description = req.Description, Destination = req.Destination,
            StartDate = req.StartDate, EndDate = req.EndDate,
            TotalBudget = req.TotalBudget, Currency = req.Currency,
            CreatedBy = UserId
        };
        db.Trips.Add(trip);
        await db.SaveChangesAsync();

        db.TripMembers.Add(new TripMember { TripId = trip.Id, UserId = UserId, Role = "admin" });
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = trip.Id },
            new TripDto(trip.Id, trip.Name, trip.Description, trip.Destination,
                trip.StartDate, trip.EndDate, trip.TotalBudget, trip.Currency,
                trip.Status, 1, 0, trip.CreatedAt));
    }

    [HttpPost("{id}/members")]
    public async Task<IActionResult> AddMember(int id, AddMemberRequest req)
    {
        var trip = await db.Trips.FirstOrDefaultAsync(t => t.Id == id && t.CreatedBy == UserId);
        if (trip == null) return NotFound();

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == req.Email);
        if (user == null) return NotFound(new { message = "User not found" });

        if (await db.TripMembers.AnyAsync(m => m.TripId == id && m.UserId == user.Id))
            return Conflict(new { message = "User already in trip" });

        db.TripMembers.Add(new TripMember { TripId = id, UserId = user.Id });
        await db.SaveChangesAsync();

        db.Notifications.Add(new Notification
        {
            UserId = user.Id,
            Title = "Trip Invitation 🗺️",
            Message = $"You've been added to trip: {trip.Name}",
            Type = "trip_invite"
        });
        await db.SaveChangesAsync();
        return Ok(new { message = "Member added" });
    }

    [HttpPost("{id}/settle")]
    public async Task<IActionResult> CreateSettlement(int id, CreateSettlementRequest req)
    {
        var isMember = await db.TripMembers.AnyAsync(m => m.TripId == id && m.UserId == UserId);
        if (!isMember) return Forbid();

        var settlement = new Settlement
        {
            TripId = id, PayerId = UserId, PayeeId = req.PayeeId,
            Amount = req.Amount, Currency = req.Currency
        };
        db.Settlements.Add(settlement);
        await db.SaveChangesAsync();
        return Ok(new { message = "Settlement recorded" });
    }

    [HttpPatch("{tripId}/settle/{settlementId}")]
    public async Task<IActionResult> ConfirmSettlement(int tripId, int settlementId)
    {
        var s = await db.Settlements.FirstOrDefaultAsync(s =>
            s.Id == settlementId && s.TripId == tripId && s.PayeeId == UserId);
        if (s == null) return NotFound();

        s.Status = "settled";
        s.SettledAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Ok(new { message = "Settlement confirmed" });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var trip = await db.Trips.FirstOrDefaultAsync(t => t.Id == id && t.CreatedBy == UserId);
        if (trip == null) return NotFound();
        db.Trips.Remove(trip);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
