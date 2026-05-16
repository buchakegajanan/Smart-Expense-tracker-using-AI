using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ExpenseTrackerAPI.Models;

public class User
{
    public int Id { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [Required, MaxLength(150)] public string Email { get; set; } = "";
    [Required] public string PasswordHash { get; set; } = "";
    public string? AvatarUrl { get; set; }
    public string Currency { get; set; } = "USD";
    public string Theme { get; set; } = "dark";
    [Column(TypeName = "decimal(12,2)")] public decimal MonthlyBudget { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Expense> Expenses { get; set; } = [];
    public ICollection<Budget> Budgets { get; set; } = [];
    public ICollection<Notification> Notifications { get; set; } = [];
    public ICollection<TripMember> TripMemberships { get; set; } = [];
}

public class Category
{
    public int Id { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    public string? Icon { get; set; }
    public string? Color { get; set; }
    public bool IsDefault { get; set; } = true;
    public int? UserId { get; set; }
    public User? User { get; set; }
    public ICollection<Expense> Expenses { get; set; } = [];
}

public class Expense
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }
    [Required, MaxLength(255)] public string Title { get; set; } = "";
    [Column(TypeName = "decimal(12,2)")] public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public DateOnly ExpenseDate { get; set; }
    public string? Description { get; set; }
    public string? ReceiptUrl { get; set; }
    public string? AiCategory { get; set; }
    [Column(TypeName = "decimal(5,2)")] public decimal? AiConfidence { get; set; }
    public string PaymentMethod { get; set; } = "cash";
    public bool IsRecurring { get; set; }
    public string? RecurringInterval { get; set; }
    public int? TripId { get; set; }
    public Trip? Trip { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<ExpenseSplit> Splits { get; set; } = [];
}

public class Budget
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }
    [Column(TypeName = "decimal(12,2)")] public decimal Amount { get; set; }
    public string Period { get; set; } = "monthly";
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    [Column(TypeName = "decimal(5,2)")] public decimal AlertThreshold { get; set; } = 80;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Trip
{
    public int Id { get; set; }
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string? Destination { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    [Column(TypeName = "decimal(12,2)")] public decimal TotalBudget { get; set; }
    public string Currency { get; set; } = "USD";
    public string? CoverImage { get; set; }
    public int CreatedBy { get; set; }
    public User Creator { get; set; } = null!;
    public string Status { get; set; } = "active";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<TripMember> Members { get; set; } = [];
    public ICollection<Expense> Expenses { get; set; } = [];
    public ICollection<Settlement> Settlements { get; set; } = [];
}

public class TripMember
{
    public int Id { get; set; }
    public int TripId { get; set; }
    public Trip Trip { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string Role { get; set; } = "member";
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}

public class ExpenseSplit
{
    public int Id { get; set; }
    public int ExpenseId { get; set; }
    public Expense Expense { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    [Column(TypeName = "decimal(12,2)")] public decimal Amount { get; set; }
    public bool IsSettled { get; set; }
    public DateTime? SettledAt { get; set; }
}

public class Settlement
{
    public int Id { get; set; }
    public int TripId { get; set; }
    public Trip Trip { get; set; } = null!;
    public int PayerId { get; set; }
    public User Payer { get; set; } = null!;
    public int PayeeId { get; set; }
    public User Payee { get; set; } = null!;
    [Column(TypeName = "decimal(12,2)")] public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string Status { get; set; } = "pending";
    public DateTime? SettledAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Notification
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    [Required, MaxLength(200)] public string Title { get; set; } = "";
    [Required] public string Message { get; set; } = "";
    public string Type { get; set; } = "info";
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class AiPrediction
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    [MaxLength(7)] public string Month { get; set; } = "";
    public string? Category { get; set; }
    [Column(TypeName = "decimal(12,2)")] public decimal? PredictedAmount { get; set; }
    [Column(TypeName = "decimal(12,2)")] public decimal? ActualAmount { get; set; }
    [Column(TypeName = "decimal(5,2)")] public decimal? Confidence { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class RefreshToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    [Required] public string Token { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
