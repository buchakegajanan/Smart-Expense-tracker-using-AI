namespace ExpenseTrackerAPI.DTOs;

// ── Auth ──────────────────────────────────────────────────────────────────────
public record RegisterRequest(string Name, string Email, string Password);
public record LoginRequest(string Email, string Password);
public record AuthResponse(string AccessToken, string RefreshToken, UserDto User);
public record RefreshRequest(string Token);

// ── User ──────────────────────────────────────────────────────────────────────
public record UserDto(int Id, string Name, string Email, string? AvatarUrl,
    string Currency, string Theme, decimal MonthlyBudget, DateTime CreatedAt);

public record UpdateProfileRequest(string Name, string? AvatarUrl,
    string Currency, string Theme, decimal MonthlyBudget);

// ── Category ──────────────────────────────────────────────────────────────────
public record CategoryDto(int Id, string Name, string? Icon, string? Color, bool IsDefault);

// ── Expense ───────────────────────────────────────────────────────────────────
public record CreateExpenseRequest(
    string Title, decimal Amount, string Currency, DateOnly ExpenseDate,
    int? CategoryId, string? Description, string? ReceiptUrl,
    string PaymentMethod, bool IsRecurring, string? RecurringInterval, int? TripId);

public record UpdateExpenseRequest(
    string Title, decimal Amount, string Currency, DateOnly ExpenseDate,
    int? CategoryId, string? Description, string PaymentMethod);

public record ExpenseDto(
    int Id, string Title, decimal Amount, string Currency, DateOnly ExpenseDate,
    string? Description, string? ReceiptUrl, string? AiCategory, decimal? AiConfidence,
    string PaymentMethod, bool IsRecurring, int? TripId,
    int UserId, string UserName,
    CategoryDto? Category, DateTime CreatedAt);

public record ExpenseFilterRequest(
    DateOnly? From, DateOnly? To, int? CategoryId,
    string? PaymentMethod, int? TripId, decimal? MinAmount, decimal? MaxAmount,
    int Page = 1, int PageSize = 20);

public record PagedResult<T>(IEnumerable<T> Items, int Total, int Page, int PageSize);

// ── Budget ────────────────────────────────────────────────────────────────────
public record CreateBudgetRequest(decimal Amount, int? CategoryId,
    string Period, DateOnly StartDate, DateOnly? EndDate, decimal AlertThreshold);

public record BudgetDto(int Id, decimal Amount, int? CategoryId, string? CategoryName,
    string Period, DateOnly StartDate, DateOnly? EndDate, decimal AlertThreshold,
    decimal Spent, decimal Remaining, decimal UsagePercent);

// ── Trip ──────────────────────────────────────────────────────────────────────
public record CreateTripRequest(string Name, string? Description, string? Destination,
    DateOnly? StartDate, DateOnly? EndDate, decimal TotalBudget, string Currency);

public record TripDto(int Id, string Name, string? Description, string? Destination,
    DateOnly? StartDate, DateOnly? EndDate, decimal TotalBudget, string Currency,
    string Status, int MemberCount, decimal TotalSpent, DateTime CreatedAt);

public record TripDetailDto(TripDto Trip, IEnumerable<TripMemberDto> Members,
    IEnumerable<ExpenseDto> Expenses, IEnumerable<SettlementDto> Settlements);

public record TripMemberDto(int UserId, string Name, string? AvatarUrl,
    string Role, decimal TotalPaid, decimal Share, decimal Balance);

public record AddMemberRequest(string Email);

// ── Settlement ────────────────────────────────────────────────────────────────
public record SettlementDto(int Id, int PayerId, string PayerName,
    int PayeeId, string PayeeName, decimal Amount, string Currency, string Status, DateTime CreatedAt);

public record CreateSettlementRequest(int TripId, int PayeeId, decimal Amount, string Currency);

// ── Analytics ─────────────────────────────────────────────────────────────────
public record DashboardSummary(
    decimal TotalThisMonth, decimal TotalLastMonth, decimal MonthlyBudget,
    decimal BudgetUsedPercent, int TotalExpenses, decimal AvgDailySpend,
    IEnumerable<CategorySpend> TopCategories,
    IEnumerable<DailySpend> DailyTrend,
    IEnumerable<MonthlySpend> MonthlyTrend,
    IEnumerable<BudgetDto> Budgets,
    IEnumerable<NotificationDto> RecentNotifications);

public record CategorySpend(string Category, string? Color, string? Icon, decimal Amount, decimal Percent);
public record DailySpend(string Date, decimal Amount);
public record MonthlySpend(string Month, decimal Amount, decimal? Predicted);

// ── Notification ──────────────────────────────────────────────────────────────
public record NotificationDto(int Id, string Title, string Message,
    string Type, bool IsRead, DateTime CreatedAt);

// ── AI ────────────────────────────────────────────────────────────────────────
public record AiCategorizeRequest(string Title, string? Description, decimal Amount);
public record AiCategorizeResponse(string Category, decimal Confidence, int? CategoryId);
public record SpendingPrediction(string Month, decimal PredictedAmount, decimal Confidence,
    IEnumerable<CategorySpend> ByCategory);
