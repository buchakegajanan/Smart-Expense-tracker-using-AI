using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ExpenseTrackerAPI.Data;

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var opt = new DbContextOptionsBuilder<AppDbContext>();
        opt.UseMySql(
            "Server=localhost;Port=3306;Database=smart_expense_tracker;User=root;Password=;",
            new MySqlServerVersion(new Version(8, 0, 0)));
        return new AppDbContext(opt.Options);
    }
}
