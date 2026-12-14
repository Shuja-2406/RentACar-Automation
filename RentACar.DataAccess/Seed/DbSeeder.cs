using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using RentACar.DataAccess.Context;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;

namespace RentACar.DataAccess.Seed
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(AppDbContext db)
        {
            if (!await db.Users.AnyAsync())
            {
                await SeedInitialDataAsync(db);
            }
            await SeedAdditionalBrandsAsync(db);
            await MigratePeugeotRenaultToSuzukiLamborghiniAsync(db);
            await EnsureAdminUsernameAsync(db);
        }

        private static async Task SeedInitialDataAsync(AppDbContext db)
        {

            // 1. Users
            var admin = CreateUser("Shuja06", "admin123", "Shuja06", UserRole.Admin);
            var staff = CreateUser("staff", "staff123", "Ahmet Yilmaz", UserRole.Employee);
            await db.Users.AddRangeAsync(admin, staff);
            await db.SaveChangesAsync();

            // 2. Branches
            var branches = new List<Branch>
            {
                new() { Name = "Istanbul Airport", City = "Istanbul", Address = "Tayakadin Mah. Terminal Cad. No:1", Phone = "+90 212 444 0001" },
                new() { Name = "Ankara Esenboga", City = "Ankara", Address = "Esenboga Havalimani Ic Hatlar", Phone = "+90 312 444 0002" },
                new() { Name = "Antalya Airport", City = "Antalya", Address = "Yesilkoy Mah. Terminal 1", Phone = "+90 242 444 0003" }
            };
            await db.Branches.AddRangeAsync(branches);
            await db.SaveChangesAsync();

            // 3. Categories
            var catEconomy = new Category { Name = "Economy", BaseDailyRate = 1200m, DepositAmount = 3000m, MinDriverAge = 21, MinLicenseYears = 2 };
            var catCompact = new Category { Name = "Compact", BaseDailyRate = 1550m, DepositAmount = 4000m, MinDriverAge = 21, MinLicenseYears = 2 };
            var catSuv = new Category { Name = "SUV", BaseDailyRate = 2400m, DepositAmount = 6000m, MinDriverAge = 23, MinLicenseYears = 3 };
            var catLuxury = new Category { Name = "Luxury", BaseDailyRate = 4500m, DepositAmount = 12000m, MinDriverAge = 25, MinLicenseYears = 5 };
            var catVan = new Category { Name = "Van", BaseDailyRate = 3200m, DepositAmount = 8000m, MinDriverAge = 23, MinLicenseYears = 3 };
            var categories = new[] { catEconomy, catCompact, catSuv, catLuxury, catVan };
            await db.Categories.AddRangeAsync(categories);
            await db.SaveChangesAsync();

            // 4. Brands & Models
            var suzuki = new Brand { Name = "Suzuki" };
            var fiat = new Brand { Name = "Fiat" };
            var toyota = new Brand { Name = "Toyota" };
            var lamborghini = new Brand { Name = "Lamborghini" };
            var bmw = new Brand { Name = "BMW" };
            var mercedes = new Brand { Name = "Mercedes-Benz" };
            await db.Brands.AddRangeAsync(suzuki, fiat, toyota, lamborghini, bmw, mercedes);
            await db.SaveChangesAsync();

            var models = new List<CarModel>
            {
                new() { BrandId = suzuki.Id, Name = "Swift" },
                new() { BrandId = suzuki.Id, Name = "Vitara" },
                new() { BrandId = fiat.Id, Name = "Egea" },
                new() { BrandId = fiat.Id, Name = "500" },
                new() { BrandId = toyota.Id, Name = "Corolla" },
                new() { BrandId = toyota.Id, Name = "C-HR" },
                new() { BrandId = lamborghini.Id, Name = "Urus" },
                new() { BrandId = lamborghini.Id, Name = "Huracan" },
                new() { BrandId = bmw.Id, Name = "320i" },
                new() { BrandId = bmw.Id, Name = "X5" },
                new() { BrandId = mercedes.Id, Name = "C200" },
                new() { BrandId = mercedes.Id, Name = "Vito" }
            };
            await db.CarModels.AddRangeAsync(models);
            await db.SaveChangesAsync();

            // 5. Vehicles (24 vehicles across 3 branches; 2 with expiring insurance within 10 days)
            var today = DateTime.Today;
            var vehicles = new List<Vehicle>
            {
                MakeVehicle("34DNV101", models[0], catEconomy, branches[0], 2024, "Pearl Red", FuelType.Hybrid, TransmissionType.Automatic, 5, 2, 14400, 1200m, VehicleStatus.Available, today.AddDays(180), today.AddDays(240)),
                MakeVehicle("34DNV102", models[0], catEconomy, branches[1], 2024, "Silver", FuelType.Gasoline, TransmissionType.Manual, 5, 2, 22200, 1100m, VehicleStatus.Available, today.AddDays(8), today.AddDays(120)),
                MakeVehicle("34DNV103", models[2], catEconomy, branches[0], 2024, "Grey", FuelType.Diesel, TransmissionType.Manual, 5, 3, 21500, 1200m, VehicleStatus.Available, today.AddDays(150), today.AddDays(200)),
                MakeVehicle("34DNV104", models[2], catEconomy, branches[2], 2024, "Blue", FuelType.Diesel, TransmissionType.Automatic, 5, 3, 15200, 1300m, VehicleStatus.Rented, today.AddDays(220), today.AddDays(300)),
                MakeVehicle("34DNV105", models[3], catEconomy, branches[2], 2024, "Red", FuelType.Hybrid, TransmissionType.Automatic, 4, 2, 9800, 1350m, VehicleStatus.Available, today.AddDays(190), today.AddDays(250)),
                MakeVehicle("06DNV201", models[1], catCompact, branches[1], 2024, "Graphite Grey", FuelType.Hybrid, TransmissionType.Automatic, 5, 4, 18100, 1700m, VehicleStatus.Available, today.AddDays(140), today.AddDays(180)),
                MakeVehicle("06DNV202", models[1], catCompact, branches[0], 2024, "Pearl White", FuelType.Hybrid, TransmissionType.Automatic, 5, 4, 24900, 1650m, VehicleStatus.Reserved, today.AddDays(95), today.AddDays(150)),
                MakeVehicle("34DNV203", models[4], catCompact, branches[0], 2024, "Pearl White", FuelType.Hybrid, TransmissionType.Automatic, 5, 4, 14300, 1750m, VehicleStatus.Available, today.AddDays(210), today.AddDays(280)),
                MakeVehicle("07DNV204", models[4], catCompact, branches[2], 2024, "Silver", FuelType.Hybrid, TransmissionType.Automatic, 5, 4, 16700, 1750m, VehicleStatus.Available, today.AddDays(200), today.AddDays(260)),
                MakeVehicle("34DNV205", models[4], catCompact, branches[1], 2023, "Blue", FuelType.Gasoline, TransmissionType.Manual, 5, 4, 41200, 1500m, VehicleStatus.Maintenance, today.AddDays(5), today.AddDays(90)),
                MakeVehicle("34DNV301", models[6], catSuv, branches[0], 2025, "Nero Noctis", FuelType.Gasoline, TransmissionType.Automatic, 5, 4, 4500, 14500m, VehicleStatus.Available, today.AddDays(240), today.AddDays(310)),
                MakeVehicle("07DNV302", models[6], catSuv, branches[2], 2025, "Matte Black", FuelType.Gasoline, TransmissionType.Automatic, 5, 4, 3200, 14800m, VehicleStatus.Available, today.AddDays(210), today.AddDays(290)),
                MakeVehicle("34DNV303", models[7], catLuxury, branches[0], 2025, "Rosso Mars", FuelType.Gasoline, TransmissionType.Automatic, 2, 2, 2800, 18500m, VehicleStatus.Rented, today.AddDays(175), today.AddDays(230)),
                MakeVehicle("06DNV304", models[7], catLuxury, branches[1], 2025, "Rosso Mars", FuelType.Gasoline, TransmissionType.Automatic, 2, 2, 3400, 18200m, VehicleStatus.Available, today.AddDays(160), today.AddDays(220)),
                MakeVehicle("34DNV305", models[5], catSuv, branches[0], 2024, "Red", FuelType.Hybrid, TransmissionType.Automatic, 5, 3, 13600, 2400m, VehicleStatus.Available, today.AddDays(250), today.AddDays(320)),
                MakeVehicle("07DNV306", models[5], catSuv, branches[2], 2024, "Silver", FuelType.Hybrid, TransmissionType.Automatic, 5, 3, 15400, 2400m, VehicleStatus.Available, today.AddDays(230), today.AddDays(290)),
                MakeVehicle("34DNV401", models[8], catLuxury, branches[0], 2024, "Sapphire Black", FuelType.Gasoline, TransmissionType.Automatic, 5, 4, 8900, 4600m, VehicleStatus.Available, today.AddDays(300), today.AddDays(340)),
                MakeVehicle("07DNV402", models[8], catLuxury, branches[2], 2024, "Alpine White", FuelType.Gasoline, TransmissionType.Automatic, 5, 4, 10200, 4500m, VehicleStatus.Available, today.AddDays(280), today.AddDays(330)),
                MakeVehicle("34DNV403", models[9], catLuxury, branches[0], 2024, "Carbon Black", FuelType.Diesel, TransmissionType.Automatic, 5, 5, 7400, 6200m, VehicleStatus.Available, today.AddDays(310), today.AddDays(350)),
                MakeVehicle("06DNV404", models[10], catLuxury, branches[1], 2024, "Obsidian Black", FuelType.Hybrid, TransmissionType.Automatic, 5, 4, 11800, 4800m, VehicleStatus.Reserved, today.AddDays(270), today.AddDays(320)),
                MakeVehicle("34DNV405", models[10], catLuxury, branches[0], 2024, "Silver", FuelType.Hybrid, TransmissionType.Automatic, 5, 4, 9100, 4800m, VehicleStatus.Available, today.AddDays(295), today.AddDays(345)),
                MakeVehicle("34DNV501", models[11], catVan, branches[0], 2024, "Black", FuelType.Diesel, TransmissionType.Automatic, 8, 7, 22400, 3400m, VehicleStatus.Available, today.AddDays(200), today.AddDays(260)),
                MakeVehicle("07DNV502", models[11], catVan, branches[2], 2024, "Silver", FuelType.Diesel, TransmissionType.Automatic, 9, 8, 18900, 3500m, VehicleStatus.Available, today.AddDays(185), today.AddDays(245)),
                MakeVehicle("06DNV503", models[11], catVan, branches[1], 2023, "White", FuelType.Diesel, TransmissionType.Manual, 8, 7, 36500, 3100m, VehicleStatus.Available, today.AddDays(150), today.AddDays(210))
            };
            await db.Vehicles.AddRangeAsync(vehicles);
            await db.SaveChangesAsync();

            // 6. Customers (12 Individual + 4 Corporate, including 1 blacklisted)
            var customers = new List<Customer>
            {
                new IndividualCustomer { FirstName = "Mehmet", LastName = "Kaya", NationalIdOrPassport = "12345678901", Phone = "+90 532 111 0001", Email = "mehmet.kaya@example.com", BirthDate = new DateTime(1992, 5, 14), LicenseNumber = "TR-340011", LicenseIssueDate = new DateTime(2014, 6, 1) },
                new IndividualCustomer { FirstName = "Ayse", LastName = "Demir", NationalIdOrPassport = "23456789012", Phone = "+90 533 222 0002", Email = "ayse.demir@example.com", BirthDate = new DateTime(1995, 8, 22), LicenseNumber = "TR-060022", LicenseIssueDate = new DateTime(2016, 9, 10) },
                new IndividualCustomer { FirstName = "Can", LastName = "Ozturk", NationalIdOrPassport = "34567890123", Phone = "+90 535 333 0003", Email = "can.ozturk@example.com", BirthDate = new DateTime(1988, 11, 3), LicenseNumber = "TR-340033", LicenseIssueDate = new DateTime(2009, 4, 15) },
                new IndividualCustomer { FirstName = "Zeynep", LastName = "Sahin", NationalIdOrPassport = "45678901234", Phone = "+90 536 444 0004", Email = "zeynep.sahin@example.com", BirthDate = new DateTime(1997, 2, 19), LicenseNumber = "TR-070044", LicenseIssueDate = new DateTime(2018, 7, 20) },
                new IndividualCustomer { FirstName = "Emre", LastName = "Aydin", NationalIdOrPassport = "56789012345", Phone = "+90 537 555 0005", Email = "emre.aydin@example.com", BirthDate = new DateTime(1990, 12, 1), LicenseNumber = "TR-340055", LicenseIssueDate = new DateTime(2011, 3, 12) },
                new IndividualCustomer { FirstName = "Elif", LastName = "Yildiz", NationalIdOrPassport = "67890123456", Phone = "+90 538 666 0006", Email = "elif.yildiz@example.com", BirthDate = new DateTime(1994, 4, 27), LicenseNumber = "TR-060066", LicenseIssueDate = new DateTime(2015, 5, 8) },
                new IndividualCustomer { FirstName = "Burak", LastName = "Celik", NationalIdOrPassport = "78901234567", Phone = "+90 539 777 0007", Email = "burak.celik@example.com", BirthDate = new DateTime(1985, 7, 9), LicenseNumber = "TR-340077", LicenseIssueDate = new DateTime(2006, 10, 1) },
                new IndividualCustomer { FirstName = "Selin", LastName = "Arslan", NationalIdOrPassport = "89012345678", Phone = "+90 541 888 0008", Email = "selin.arslan@example.com", BirthDate = new DateTime(1999, 1, 30), LicenseNumber = "TR-070088", LicenseIssueDate = new DateTime(2020, 2, 14) },
                new IndividualCustomer { FirstName = "Kerem", LastName = "Koc", NationalIdOrPassport = "90123456789", Phone = "+90 542 999 0009", Email = "kerem.koc@example.com", BirthDate = new DateTime(2004, 6, 11), LicenseNumber = "TR-340099", LicenseIssueDate = new DateTime(2023, 8, 5) },
                new IndividualCustomer { FirstName = "Deniz", LastName = "Kurt", NationalIdOrPassport = "11223344556", Phone = "+90 543 101 0010", Email = "deniz.kurt@example.com", BirthDate = new DateTime(1991, 9, 17), LicenseNumber = "TR-340100", LicenseIssueDate = new DateTime(2012, 11, 22), IsBlacklisted = true },
                new IndividualCustomer { FirstName = "Mert", LastName = "Aksoy", NationalIdOrPassport = "22334455667", Phone = "+90 544 202 0011", Email = "mert.aksoy@example.com", BirthDate = new DateTime(1987, 3, 25), LicenseNumber = "TR-060111", LicenseIssueDate = new DateTime(2008, 7, 19) },
                new IndividualCustomer { FirstName = "Ece", LastName = "Bulut", NationalIdOrPassport = "33445566778", Phone = "+90 545 303 0012", Email = "ece.bulut@example.com", BirthDate = new DateTime(1996, 10, 8), LicenseNumber = "TR-070122", LicenseIssueDate = new DateTime(2017, 1, 28) },
                new CorporateCustomer { CompanyName = "Anatolia Tech A.S.", TaxNumber = "1234567890", FirstName = "Hakan", LastName = "Turan", NationalIdOrPassport = "44556677889", Phone = "+90 212 500 1001", Email = "fleet@anatoliatech.com", BirthDate = new DateTime(1984, 5, 10), LicenseNumber = "TR-340201", LicenseIssueDate = new DateTime(2005, 6, 15) },
                new CorporateCustomer { CompanyName = "Bosphorus Logistics Ltd.", TaxNumber = "2345678901", FirstName = "Murat", LastName = "Gunes", NationalIdOrPassport = "55667788990", Phone = "+90 216 500 2002", Email = "ops@bosphoruslog.com", BirthDate = new DateTime(1982, 8, 18), LicenseNumber = "TR-340202", LicenseIssueDate = new DateTime(2003, 4, 20) },
                new CorporateCustomer { CompanyName = "Riviera Tourism", TaxNumber = "3456789012", FirstName = "Seda", LastName = "Akman", NationalIdOrPassport = "66778899001", Phone = "+90 242 500 3003", Email = "booking@rivieratour.com", BirthDate = new DateTime(1989, 12, 4), LicenseNumber = "TR-070203", LicenseIssueDate = new DateTime(2010, 9, 1) },
                new CorporateCustomer { CompanyName = "Capital Consulting", TaxNumber = "4567890123", FirstName = "Ozan", LastName = "Erdem", NationalIdOrPassport = "77889900112", Phone = "+90 312 500 4004", Email = "travel@capitalcons.com", BirthDate = new DateTime(1986, 7, 29), LicenseNumber = "TR-060204", LicenseIssueDate = new DateTime(2007, 5, 11) }
            };
            await db.Customers.AddRangeAsync(customers);
            await db.SaveChangesAsync();

            // 7. Extra Services
            var extras = new List<ExtraService>
            {
                new() { Name = "GPS Navigation", PricePerDay = 120m },
                new() { Name = "Baby Seat", PricePerDay = 150m },
                new() { Name = "Additional Driver", PricePerDay = 200m },
                new() { Name = "Full Coverage Insurance", PricePerDay = 350m }
            };
            await db.ExtraServices.AddRangeAsync(extras);
            await db.SaveChangesAsync();

            // 8. 48 Past Completed Rentals across the last 6 months (for rich dashboard charts)
            var rng = new Random(42);
            var pastRentals = new List<Rental>();
            for (int i = 0; i < 48; i++)
            {
                int daysAgo = rng.Next(5, 175);
                int duration = rng.Next(2, 9);
                var pickup = today.AddDays(-daysAgo);
                var plannedReturn = pickup.AddDays(duration);
                var vehicle = vehicles[rng.Next(vehicles.Count)];
                var customer = customers[rng.Next(customers.Count - 1)];
                if (customer.IsBlacklisted) customer = customers[0];

                decimal discount = customer.GetDiscountRate();
                decimal baseTotal = vehicle.DailyPrice * duration * (1 - discount);
                decimal extrasTotal = (i % 3 == 0) ? extras[i % extras.Count].PricePerDay * duration : 0m;
                decimal lateFee = (i % 7 == 0) ? vehicle.DailyPrice * 1.5m : 0m;
                decimal total = Math.Round(baseTotal + extrasTotal + lateFee, 2);

                pastRentals.Add(new Rental
                {
                    CustomerId = customer.Id,
                    VehicleId = vehicle.Id,
                    UserId = (i % 2 == 0) ? admin.Id : staff.Id,
                    PickupDate = pickup,
                    PlannedReturnDate = plannedReturn,
                    ActualReturnDate = (i % 7 == 0) ? plannedReturn.AddDays(1) : plannedReturn,
                    StartKm = Math.Max(1000, vehicle.Mileage - (48 - i) * 300),
                    EndKm = Math.Max(1200, vehicle.Mileage - (48 - i) * 300 + duration * 180),
                    FuelOut = 100,
                    FuelIn = 100,
                    DailyRate = vehicle.DailyPrice,
                    ExtrasTotal = extrasTotal,
                    LateFee = lateFee,
                    TotalAmount = total,
                    Status = RentalStatus.Completed
                });
            }

            // 2 Active Rentals matching the Rented vehicles
            var active1 = new Rental
            {
                CustomerId = customers[0].Id,
                VehicleId = vehicles[3].Id,
                UserId = staff.Id,
                PickupDate = today.AddDays(-2),
                PlannedReturnDate = today.AddDays(2),
                StartKm = vehicles[3].Mileage - 350,
                FuelOut = 100,
                DailyRate = vehicles[3].DailyPrice,
                ExtrasTotal = 700m,
                LateFee = 0m,
                TotalAmount = vehicles[3].DailyPrice * 4 + 700m,
                Status = RentalStatus.Active
            };
            var active2 = new Rental
            {
                CustomerId = customers[12].Id,
                VehicleId = vehicles[12].Id,
                UserId = admin.Id,
                PickupDate = today.AddDays(-5),
                PlannedReturnDate = today.AddDays(-1), // Overdue for demo!
                StartKm = vehicles[12].Mileage - 620,
                FuelOut = 100,
                DailyRate = vehicles[12].DailyPrice,
                ExtrasTotal = 0m,
                LateFee = 0m,
                TotalAmount = vehicles[12].DailyPrice * 4 * 0.85m,
                Status = RentalStatus.Overdue
            };
            pastRentals.Add(active1);
            pastRentals.Add(active2);

            await db.Rentals.AddRangeAsync(pastRentals);
            await db.SaveChangesAsync();

            // Payments for all completed + active rentals
            var payments = pastRentals.Select((r, idx) => new Payment
            {
                RentalId = r.Id,
                Amount = r.TotalAmount,
                Date = r.ActualReturnDate ?? r.PickupDate,
                Method = (PaymentMethod)((idx % 3) + 1),
                Type = PaymentType.Rental
            }).ToList();
            await db.Payments.AddRangeAsync(payments);

            // 2 Upcoming Reservations matching the Reserved vehicles
            await db.Reservations.AddRangeAsync(
                new Reservation
                {
                    CustomerId = customers[1].Id,
                    VehicleId = vehicles[6].Id,
                    PickupBranchId = branches[0].Id,
                    ReturnBranchId = branches[0].Id,
                    StartDate = today.AddDays(1),
                    EndDate = today.AddDays(5),
                    Status = ReservationStatus.Confirmed
                },
                new Reservation
                {
                    CustomerId = customers[13].Id,
                    VehicleId = vehicles[19].Id,
                    PickupBranchId = branches[1].Id,
                    ReturnBranchId = branches[0].Id,
                    StartDate = today.AddDays(2),
                    EndDate = today.AddDays(7),
                    Status = ReservationStatus.Pending
                });

            // 1 Maintenance record matching the Maintenance vehicle
            await db.Maintenances.AddAsync(new Maintenance
            {
                VehicleId = vehicles[9].Id,
                Type = "Periodic 40,000 km Service",
                Description = "Oil change, brake pads inspection, and filter replacement.",
                StartDate = today.AddDays(-1),
                Cost = 6500m,
                Km = vehicles[9].Mileage
            });

            await db.SaveChangesAsync();
        }

        /// <summary>
        /// Idempotently seeds Audi, Honda, and Volkswagen models & vehicles into existing or fresh databases.
        /// </summary>
        private static async Task SeedAdditionalBrandsAsync(AppDbContext db)
        {
            if (await db.Brands.AnyAsync(b => b.Name == "Audi"))
                return;

            var branches = await db.Branches.OrderBy(b => b.Id).ToListAsync();
            var categories = await db.Categories.ToDictionaryAsync(c => c.Name);
            if (branches.Count == 0 || !categories.ContainsKey("Luxury"))
                return;

            var audi = new Brand { Name = "Audi" };
            var honda = new Brand { Name = "Honda" };
            var vw = new Brand { Name = "Volkswagen" };
            await db.Brands.AddRangeAsync(audi, honda, vw);
            await db.SaveChangesAsync();

            var a4 = new CarModel { BrandId = audi.Id, Name = "A4" };
            var q7 = new CarModel { BrandId = audi.Id, Name = "Q7" };
            var civic = new CarModel { BrandId = honda.Id, Name = "Civic" };
            var crv = new CarModel { BrandId = honda.Id, Name = "CR-V" };
            var golf = new CarModel { BrandId = vw.Id, Name = "Golf" };
            var passat = new CarModel { BrandId = vw.Id, Name = "Passat" };
            await db.CarModels.AddRangeAsync(a4, q7, civic, crv, golf, passat);
            await db.SaveChangesAsync();

            var today = DateTime.Today;
            var b0 = branches[0];
            var b1 = branches.Count > 1 ? branches[1] : b0;
            var b2 = branches.Count > 2 ? branches[2] : b0;

            var newVehicles = new List<Vehicle>
            {
                MakeVehicle("34DNV601", a4, categories["Luxury"], b0, 2025, "Daytona Grey", FuelType.Hybrid, TransmissionType.Automatic, 5, 4, 6200, 4900m, VehicleStatus.Available, today.AddDays(320), today.AddDays(360)),
                MakeVehicle("34DNV602", q7, categories["Luxury"], b0, 2025, "Mythos Black", FuelType.Diesel, TransmissionType.Automatic, 7, 6, 4800, 6800m, VehicleStatus.Available, today.AddDays(330), today.AddDays(365)),
                MakeVehicle("06DNV603", civic, categories["Compact"], b1, 2025, "Pearl White", FuelType.Gasoline, TransmissionType.Automatic, 5, 4, 9400, 1850m, VehicleStatus.Available, today.AddDays(260), today.AddDays(310)),
                MakeVehicle("07DNV604", crv, categories["SUV"], b2, 2025, "Midnight Steel", FuelType.Hybrid, TransmissionType.Automatic, 5, 5, 8100, 2950m, VehicleStatus.Available, today.AddDays(275), today.AddDays(330)),
                MakeVehicle("34DNV605", golf, categories["Compact"], b0, 2025, "Royal Red", FuelType.Gasoline, TransmissionType.Automatic, 5, 3, 7300, 1950m, VehicleStatus.Available, today.AddDays(290), today.AddDays(340)),
                MakeVehicle("06DNV606", passat, categories["Compact"], b1, 2024, "Reflex Silver", FuelType.Diesel, TransmissionType.Automatic, 5, 5, 14500, 2450m, VehicleStatus.Available, today.AddDays(240), today.AddDays(300))
            };
            await db.Vehicles.AddRangeAsync(newVehicles);
            await db.SaveChangesAsync();
        }

        /// <summary>
        /// In-place migration for existing databases: replaces Renault (Clio/Megane) with Suzuki (Swift/Vitara)
        /// and Peugeot (2008/3008) with Lamborghini (Urus/Huracan) while preserving all rental & reservation history.
        /// </summary>
        private static async Task MigratePeugeotRenaultToSuzukiLamborghiniAsync(AppDbContext db)
        {
            bool changed = false;
            var categories = await db.Categories.ToDictionaryAsync(c => c.Name);

            var renault = await db.Brands.Include(b => b.Models).FirstOrDefaultAsync(b => b.Name == "Renault");
            if (renault != null)
            {
                renault.Name = "Suzuki";
                foreach (var m in renault.Models)
                {
                    if (m.Name == "Clio")
                    {
                        m.Name = "Swift";
                        var cars = await db.Vehicles.Where(v => v.CarModelId == m.Id).ToListAsync();
                        foreach (var v in cars)
                        {
                            v.Color = "Pearl Red";
                            v.FuelType = FuelType.Hybrid;
                            v.DailyPrice = 1200m;
                            v.Image = null;
                        }
                    }
                    else if (m.Name == "Megane")
                    {
                        m.Name = "Vitara";
                        var cars = await db.Vehicles.Where(v => v.CarModelId == m.Id).ToListAsync();
                        foreach (var v in cars)
                        {
                            v.Color = "Graphite Grey";
                            v.FuelType = FuelType.Hybrid;
                            v.DailyPrice = 1700m;
                            v.Image = null;
                        }
                    }
                }
                changed = true;
            }

            var peugeot = await db.Brands.Include(b => b.Models).FirstOrDefaultAsync(b => b.Name == "Peugeot");
            if (peugeot != null)
            {
                peugeot.Name = "Lamborghini";
                foreach (var m in peugeot.Models)
                {
                    if (m.Name == "2008")
                    {
                        m.Name = "Urus";
                        var cars = await db.Vehicles.Where(v => v.CarModelId == m.Id).ToListAsync();
                        foreach (var v in cars)
                        {
                            v.Year = 2025;
                            v.Color = "Nero Noctis";
                            v.FuelType = FuelType.Gasoline;
                            v.Transmission = TransmissionType.Automatic;
                            v.Seats = 5;
                            v.LuggageCount = 4;
                            v.DailyPrice = 14500m;
                            if (categories.TryGetValue("SUV", out var catSuv)) v.CategoryId = catSuv.Id;
                            v.Image = null;
                        }
                    }
                    else if (m.Name == "3008")
                    {
                        m.Name = "Huracan";
                        var cars = await db.Vehicles.Where(v => v.CarModelId == m.Id).ToListAsync();
                        foreach (var v in cars)
                        {
                            v.Year = 2025;
                            v.Color = "Rosso Mars";
                            v.FuelType = FuelType.Gasoline;
                            v.Transmission = TransmissionType.Automatic;
                            v.Seats = 2;
                            v.LuggageCount = 2;
                            v.DailyPrice = 18500m;
                            if (categories.TryGetValue("Luxury", out var catLux)) v.CategoryId = catLux.Id;
                            v.Image = null;
                        }
                    }
                }
                changed = true;
            }

            if (changed)
                await db.SaveChangesAsync();
        }

        private static async Task EnsureAdminUsernameAsync(AppDbContext db)
        {
            var oldAdmin = await db.Users.FirstOrDefaultAsync(u => u.Username == "admin");
            if (oldAdmin != null && !await db.Users.AnyAsync(u => u.Username == "Shuja06"))
            {
                oldAdmin.Username = "Shuja06";
                oldAdmin.FullName = "Shuja06";
                await db.SaveChangesAsync();
            }
        }

        private static User CreateUser(string username, string password, string fullName, UserRole role)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
            return new User
            {
                Username = username,
                PasswordHash = hash,
                PasswordSalt = salt,
                FullName = fullName,
                Role = role,
                IsActive = true
            };
        }

        private static Vehicle MakeVehicle(
            string plate, CarModel model, Category category, Branch branch,
            int year, string color, FuelType fuel, TransmissionType transmission,
            int seats, int luggage, int mileage, decimal dailyPrice, VehicleStatus status,
            DateTime insuranceExpiry, DateTime inspectionExpiry)
        {
            return new Vehicle
            {
                Plate = plate,
                CarModelId = model.Id,
                CategoryId = category.Id,
                BranchId = branch.Id,
                Year = year,
                Color = color,
                FuelType = fuel,
                Transmission = transmission,
                Seats = seats,
                LuggageCount = luggage,
                Mileage = mileage,
                DailyPrice = dailyPrice,
                Status = status,
                InsuranceExpiry = insuranceExpiry,
                InspectionExpiry = inspectionExpiry
            };
        }
    }
}
