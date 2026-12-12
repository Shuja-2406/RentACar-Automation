using Microsoft.EntityFrameworkCore;
using RentACar.DataAccess.Context;
using RentACar.DataAccess.Seed;

namespace RentACar.Business.Services
{
    public static class DatabaseBootstrapper
    {
        public static async Task InitializeAsync(string connectionString)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(connectionString)
                .Options;

            await using var db = new AppDbContext(options);
            await db.Database.MigrateAsync();
            await DbSeeder.SeedAsync(db);
        }
    }
}
