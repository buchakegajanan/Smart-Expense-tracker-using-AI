using Microsoft.EntityFrameworkCore;
using ExpenseTrackerAPI.Models;

namespace ExpenseTrackerAPI.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<TripMember> TripMembers => Set<TripMember>();
    public DbSet<ExpenseSplit> ExpenseSplits => Set<ExpenseSplit>();
    public DbSet<Settlement> Settlements => Set<Settlement>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AiPrediction> AiPredictions => Set<AiPrediction>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<User>().HasIndex(u => u.Email).IsUnique();

        mb.Entity<TripMember>()
            .HasIndex(tm => new { tm.TripId, tm.UserId }).IsUnique();

        mb.Entity<Trip>()
            .HasOne(t => t.Creator)
            .WithMany()
            .HasForeignKey(t => t.CreatedBy)
            .OnDelete(DeleteBehavior.Cascade);

        mb.Entity<Settlement>()
            .HasOne(s => s.Payer).WithMany().HasForeignKey(s => s.PayerId).OnDelete(DeleteBehavior.Cascade);
        mb.Entity<Settlement>()
            .HasOne(s => s.Payee).WithMany().HasForeignKey(s => s.PayeeId).OnDelete(DeleteBehavior.Restrict);

        mb.Entity<ExpenseSplit>()
            .HasOne(es => es.User).WithMany().HasForeignKey(es => es.UserId).OnDelete(DeleteBehavior.Cascade);

        // Seed default categories
        mb.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Food & Dining", Icon = "utensils", Color = "#FF6B6B", IsDefault = true },
            new Category { Id = 2, Name = "Transportation", Icon = "car", Color = "#4ECDC4", IsDefault = true },
            new Category { Id = 3, Name = "Shopping", Icon = "shopping-bag", Color = "#45B7D1", IsDefault = true },
            new Category { Id = 4, Name = "Entertainment", Icon = "film", Color = "#96CEB4", IsDefault = true },
            new Category { Id = 5, Name = "Healthcare", Icon = "heart-pulse", Color = "#FFEAA7", IsDefault = true },
            new Category { Id = 6, Name = "Housing", Icon = "home", Color = "#DDA0DD", IsDefault = true },
            new Category { Id = 7, Name = "Travel", Icon = "plane", Color = "#98D8C8", IsDefault = true },
            new Category { Id = 8, Name = "Education", Icon = "book", Color = "#F7DC6F", IsDefault = true },
            new Category { Id = 9, Name = "Utilities", Icon = "zap", Color = "#BB8FCE", IsDefault = true },
            new Category { Id = 10, Name = "Personal Care", Icon = "user", Color = "#85C1E9", IsDefault = true },
            new Category { Id = 11, Name = "Investments", Icon = "trending-up", Color = "#82E0AA", IsDefault = true },
            new Category { Id = 12, Name = "Others", Icon = "more-horizontal", Color = "#AEB6BF", IsDefault = true }
        );
    }
}
