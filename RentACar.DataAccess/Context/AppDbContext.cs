using Microsoft.EntityFrameworkCore;
using RentACar.Entities.Models;

namespace RentACar.DataAccess.Context
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<Branch> Branches => Set<Branch>();
        public DbSet<Brand> Brands => Set<Brand>();
        public DbSet<CarModel> CarModels => Set<CarModel>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Vehicle> Vehicles => Set<Vehicle>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<IndividualCustomer> IndividualCustomers => Set<IndividualCustomer>();
        public DbSet<CorporateCustomer> CorporateCustomers => Set<CorporateCustomer>();
        public DbSet<Reservation> Reservations => Set<Reservation>();
        public DbSet<Rental> Rentals => Set<Rental>();
        public DbSet<ExtraService> ExtraServices => Set<ExtraService>();
        public DbSet<RentalExtra> RentalExtras => Set<RentalExtra>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<Maintenance> Maintenances => Set<Maintenance>();
        public DbSet<DamageReport> DamageReports => Set<DamageReport>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // TPH Inheritance for Customer
            modelBuilder.Entity<Customer>()
                .HasDiscriminator<string>("CustomerType")
                .HasValue<IndividualCustomer>("Individual")
                .HasValue<CorporateCustomer>("Corporate");

            // Unique constraints
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<Vehicle>()
                .HasIndex(v => v.Plate)
                .IsUnique();

            // Query performance indexes
            modelBuilder.Entity<Vehicle>()
                .HasIndex(v => v.Status);

            modelBuilder.Entity<Rental>()
                .HasIndex(r => r.Status);

            // Composite PK for RentalExtra
            modelBuilder.Entity<RentalExtra>()
                .HasKey(re => new { re.RentalId, re.ExtraServiceId });

            // Restrict delete paths to protect rental history and avoid SQL Server multiple cascade paths
            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.Customer)
                .WithMany(c => c.Reservations)
                .HasForeignKey(r => r.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.Vehicle)
                .WithMany(v => v.Reservations)
                .HasForeignKey(r => r.VehicleId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.PickupBranch)
                .WithMany()
                .HasForeignKey(r => r.PickupBranchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.ReturnBranch)
                .WithMany()
                .HasForeignKey(r => r.ReturnBranchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Rental>()
                .HasOne(r => r.Customer)
                .WithMany(c => c.Rentals)
                .HasForeignKey(r => r.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Rental>()
                .HasOne(r => r.Vehicle)
                .WithMany(v => v.Rentals)
                .HasForeignKey(r => r.VehicleId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Rental>()
                .HasOne(r => r.User)
                .WithMany(u => u.Rentals)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Rental>()
                .HasOne(r => r.Reservation)
                .WithOne(res => res.Rental)
                .HasForeignKey<Rental>(r => r.ReservationId)
                .OnDelete(DeleteBehavior.SetNull);

            // Uniform decimal(18,2) precision across all monetary columns
            foreach (var property in modelBuilder.Model.GetEntityTypes()
                         .SelectMany(t => t.GetProperties())
                         .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
            {
                property.SetColumnType("decimal(18,2)");
            }
        }
    }
}
