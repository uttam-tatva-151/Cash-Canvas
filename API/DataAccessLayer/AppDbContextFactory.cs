using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CashCanvas.Data
{
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            DbContextOptionsBuilder<AppDbContext>    optionsBuilder = new ();
            optionsBuilder.UseNpgsql("Host=localhost;Database=CashCanvas_ExpenseTrackerSystem;Username=postgres;Password=Tatva@123");

            return new AppDbContext(optionsBuilder.Options);
        }
    }
}