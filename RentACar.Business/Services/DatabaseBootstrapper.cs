using Microsoft.EntityFrameworkCore;
using RentACar.DataAccess.Context;
using RentACar.DataAccess.Seed;

namespace RentACar.Business.Services
{
    public static class DatabaseBootstrapper
    {
        public static async Task InitializeAsync(string connectionString)
        {
            bool isSqlite = AppServices.IsSqlite(connectionString);
            var builder = new DbContextOptionsBuilder<AppDbContext>();
            if (isSqlite)
                builder.UseSqlite(AppServices.ResolveSqlitePath(connectionString));
            else
                builder.UseSqlServer(connectionString);

            await using var db = new AppDbContext(builder.Options);
            if (isSqlite)
                await db.Database.EnsureCreatedAsync();
            else
                await db.Database.MigrateAsync();

            await DbSeeder.SeedAsync(db);
        }
    }
}
