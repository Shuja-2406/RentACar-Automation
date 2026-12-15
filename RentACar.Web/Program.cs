using System.Text.Json.Serialization;
using RentACar.AI.Services;
using RentACar.Business.Exceptions;
using RentACar.Business.Services;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

string connStr = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Server=(localdb)\\MSSQLLocalDB;Database=RentACarDb;Trusted_Connection=True;TrustServerCertificate=True;";

string geminiKey = builder.Configuration["AI:GeminiApiKey"]
    ?? builder.Configuration["Ai:GeminiApiKey"]
    ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY")
    ?? string.Empty;
string geminiModel = builder.Configuration["AI:GeminiModel"]
    ?? builder.Configuration["Ai:GeminiModel"]
    ?? "gemini-2.5-flash";
string ollamaUrl = builder.Configuration["Ai:OllamaUrl"] ?? "http://localhost:11434";
string ollamaModel = builder.Configuration["Ai:OllamaModel"] ?? "llama3.2";

var appServices = new AppServices(connStr);
IAiService aiService = new CompositeAiService(geminiKey, geminiModel, ollamaUrl, ollamaModel);

builder.Services.AddSingleton(appServices);
builder.Services.AddSingleton(aiService);

var app = builder.Build();

// Ensure DB migrated & seeded on startup (shared with Desktop App!)
await DatabaseBootstrapper.InitializeAsync(connStr);

app.UseDefaultFiles();
app.UseStaticFiles();

// Centralized clean error wrapper for API calls
static async Task<IResult> Handle(Func<Task<IResult>> action)
{
    try
    {
        return await action();
    }
    catch (AppException ex)
    {
        return Results.BadRequest(new { error = ex.ResourceKey, args = ex.Args, message = ex.Message });
    }
    catch (Exception ex)
    {
        return Results.Problem(detail: ex.Message, statusCode: 500);
    }
}

static string ResolveImageFile(Vehicle v)
{
    string m = (v.CarModel?.Name ?? string.Empty).Trim().ToLowerInvariant();
    return m switch
    {
        "swift" => "model_suzuki_swift.jpg",
        "vitara" => "model_suzuki_vitara.jpg",
        "egea" => "model_egea.jpg",
        "500" => "model_500.jpg",
        "corolla" => "model_corolla.jpg",
        "c-hr" => "model_chr.jpg",
        "urus" => "model_lambo_urus.jpg",
        "huracan" or "huracán" => "model_lambo_huracan.jpg",
        "320i" => "model_320i.jpg",
        "x5" => "model_x5.jpg",
        "c200" => "model_c200.jpg",
        "vito" => "model_vito.jpg",
        "a4" => "model_audi_a4.jpg",
        "q7" => "model_audi_q7.jpg",
        "civic" => "model_honda_civic.jpg",
        "cr-v" => "model_honda_crv.jpg",
        "golf" => "model_vw_golf.jpg",
        "passat" => "model_vw_passat.jpg",
        _ => "model_suzuki_swift.jpg"
    };
}

static object MapVehicle(Vehicle v) => new
{
    v.Id,
    v.Plate,
    v.CarModelId,
    BrandName = v.CarModel?.Brand?.Name ?? "-",
    ModelName = v.CarModel?.Name ?? "-",
    FullTitle = $"{v.CarModel?.Brand?.Name} {v.CarModel?.Name}".Trim(),
    v.CategoryId,
    CategoryName = v.Category?.Name ?? "-",
    v.BranchId,
    BranchName = v.Branch?.Name ?? "-",
    BranchCity = v.Branch?.City ?? "-",
    v.Year,
    v.Color,
    FuelType = v.FuelType.ToString(),
    Transmission = v.Transmission.ToString(),
    v.Seats,
    v.LuggageCount,
    v.Mileage,
    v.DailyPrice,
    Status = v.Status.ToString(),
    v.InsuranceExpiry,
    v.InspectionExpiry,
    ImageUrl = $"/images/{ResolveImageFile(v)}"
};

// ---------------- AUTH ----------------
app.MapPost("/api/auth/login", (LoginDto dto, AppServices svc) => Handle(async () =>
{
    var user = await svc.CreateAuthService().LoginAsync(dto.Username, dto.Password);
    if (user == null) return Results.Unauthorized();
    return Results.Ok(new { user.Id, user.Username, user.FullName, Role = user.Role.ToString() });
}));

// ---------------- DASHBOARD ----------------
app.MapGet("/api/dashboard", (AppServices svc) => Handle(async () =>
{
    var summary = await svc.CreateDashboardService().GetSummaryAsync();
    var expiring = await svc.CreateVehicleService().GetExpiringAlertsAsync(15);
    return Results.Ok(new { summary, expiringCount = expiring.Count });
}));

// ---------------- VEHICLES ----------------
app.MapGet("/api/vehicles", (AppServices svc) => Handle(async () =>
{
    var list = await svc.CreateVehicleService().GetAllAsync();
    return Results.Ok(list.Select(MapVehicle));
}));

app.MapGet("/api/vehicles/available", (DateTime start, DateTime end, int? branchId, AppServices svc) => Handle(async () =>
{
    var list = await svc.CreateVehicleService().GetAvailableAsync(start, end, branchId);
    return Results.Ok(list.Select(MapVehicle));
}));

app.MapPost("/api/vehicles", (VehicleSaveDto dto, AppServices svc) => Handle(async () =>
{
    var v = new Vehicle
    {
        Id = dto.Id,
        Plate = dto.Plate,
        CarModelId = dto.CarModelId,
        CategoryId = dto.CategoryId,
        BranchId = dto.BranchId,
        Year = dto.Year,
        Color = dto.Color,
        FuelType = Enum.Parse<FuelType>(dto.FuelType, true),
        Transmission = Enum.Parse<TransmissionType>(dto.Transmission, true),
        Seats = dto.Seats,
        LuggageCount = dto.LuggageCount,
        Mileage = dto.Mileage,
        DailyPrice = dto.DailyPrice,
        Status = Enum.Parse<VehicleStatus>(dto.Status, true),
        InsuranceExpiry = dto.InsuranceExpiry ?? DateTime.Today.AddMonths(6),
        InspectionExpiry = dto.InspectionExpiry ?? DateTime.Today.AddMonths(12)
    };
    var saved = await svc.CreateVehicleService().SaveAsync(v);
    return Results.Ok(new { saved.Id });
}));

app.MapDelete("/api/vehicles/{id:int}", (int id, AppServices svc) => Handle(async () =>
{
    await svc.CreateVehicleService().DeleteAsync(id);
    return Results.Ok();
}));

// ---------------- CUSTOMERS ----------------
app.MapGet("/api/customers", (AppServices svc) => Handle(async () =>
{
    var list = await svc.CreateCustomerService().GetAllAsync();
    return Results.Ok(list.Select(c => new
    {
        c.Id,
        Type = c is CorporateCustomer ? "Corporate" : "Individual",
        DisplayName = c.GetDisplayName(),
        c.FirstName,
        c.LastName,
        CompanyName = (c as CorporateCustomer)?.CompanyName,
        TaxNumber = (c as CorporateCustomer)?.TaxNumber,
        c.NationalIdOrPassport,
        c.Phone,
        c.Email,
        c.BirthDate,
        c.Age,
        c.LicenseNumber,
        c.LicenseIssueDate,
        c.LicenseYears,
        c.IsBlacklisted,
        DiscountRate = c.GetDiscountRate(),
        RentalCount = c.Rentals?.Count ?? 0,
        TotalSpent = c.Rentals?.Sum(r => r.TotalAmount) ?? 0m
    }));
}));

app.MapPost("/api/customers", (CustomerSaveDto dto, AppServices svc) => Handle(async () =>
{
    Customer c = string.Equals(dto.Type, "Corporate", StringComparison.OrdinalIgnoreCase)
        ? new CorporateCustomer { CompanyName = dto.CompanyName ?? "", TaxNumber = dto.TaxNumber ?? "" }
        : new IndividualCustomer();

    c.Id = dto.Id;
    c.FirstName = dto.FirstName;
    c.LastName = dto.LastName;
    c.NationalIdOrPassport = dto.NationalIdOrPassport;
    c.Phone = dto.Phone;
    c.Email = dto.Email;
    c.BirthDate = dto.BirthDate;
    c.LicenseNumber = dto.LicenseNumber;
    c.LicenseIssueDate = dto.LicenseIssueDate;
    c.IsBlacklisted = dto.IsBlacklisted;

    var saved = await svc.CreateCustomerService().SaveAsync(c);
    return Results.Ok(new { saved.Id });
}));

app.MapPost("/api/customers/{id:int}/blacklist", (int id, BlacklistDto dto, AppServices svc) => Handle(async () =>
{
    await svc.CreateCustomerService().SetBlacklistedAsync(id, dto.IsBlacklisted);
    return Results.Ok();
}));

app.MapDelete("/api/customers/{id:int}", (int id, AppServices svc) => Handle(async () =>
{
    await svc.CreateCustomerService().DeleteAsync(id);
    return Results.Ok();
}));

// ---------------- RENTALS & RETURNS ----------------
app.MapGet("/api/rentals", (AppServices svc) => Handle(async () =>
{
    var list = await svc.CreateRentalService().GetAllAsync();
    return Results.Ok(list.Select(r => new
    {
        r.Id,
        r.PickupDate,
        r.PlannedReturnDate,
        r.ActualReturnDate,
        r.StartKm,
        r.EndKm,
        r.FuelOut,
        r.FuelIn,
        r.DailyRate,
        r.ExtrasTotal,
        r.LateFee,
        r.TotalAmount,
        Status = r.Status.ToString(),
        IsOverdue = r.Status == RentalStatus.Overdue || (r.Status == RentalStatus.Active && r.PlannedReturnDate.Date < DateTime.Today),
        CustomerName = r.Customer?.GetDisplayName() ?? "-",
        CustomerIdNo = r.Customer?.NationalIdOrPassport ?? "-",
        CustomerPhone = r.Customer?.Phone ?? "-",
        CustomerEmail = r.Customer?.Email ?? "-",
        CustomerLicense = r.Customer?.LicenseNumber ?? "-",
        VehicleId = r.VehicleId,
        Plate = r.Vehicle?.Plate ?? "-",
        VehicleName = $"{r.Vehicle?.CarModel?.Brand?.Name} {r.Vehicle?.CarModel?.Name}".Trim(),
        VehicleYear = r.Vehicle?.Year ?? 2024,
        CategoryName = r.Vehicle?.Category?.Name ?? "-",
        BranchName = r.Vehicle?.Branch?.Name ?? "-",
        ImageUrl = r.Vehicle != null ? $"/images/{ResolveImageFile(r.Vehicle)}" : "/images/model_suzuki_swift.jpg",
        AgentName = r.User?.FullName ?? "DriveNova Agent"
    }));
}));

app.MapGet("/api/rentals/active", (AppServices svc) => Handle(async () =>
{
    var list = await svc.CreateRentalService().GetActiveOrOverdueAsync();
    return Results.Ok(list.Select(r => new
    {
        r.Id,
        r.PickupDate,
        r.PlannedReturnDate,
        r.StartKm,
        r.FuelOut,
        r.DailyRate,
        r.TotalAmount,
        Status = r.Status.ToString(),
        IsOverdue = r.Status == RentalStatus.Overdue || r.PlannedReturnDate.Date < DateTime.Today,
        CustomerName = r.Customer?.GetDisplayName() ?? "-",
        Plate = r.Vehicle?.Plate ?? "-",
        VehicleName = $"{r.Vehicle?.CarModel?.Brand?.Name} {r.Vehicle?.CarModel?.Name}".Trim(),
        ImageUrl = r.Vehicle != null ? $"/images/{ResolveImageFile(r.Vehicle)}" : "/images/model_suzuki_swift.jpg"
    }));
}));

app.MapPost("/api/rentals/quote", (QuoteDto dto, AppServices svc) => Handle(async () =>
{
    var vehicles = await svc.CreateVehicleService().GetAllAsync();
    var v = vehicles.FirstOrDefault(x => x.Id == dto.VehicleId);
    if (v == null) return Results.NotFound();

    Customer cust = new IndividualCustomer();
    if (dto.CustomerId.HasValue)
    {
        var customers = await svc.CreateCustomerService().GetAllAsync();
        cust = customers.FirstOrDefault(x => x.Id == dto.CustomerId.Value) ?? cust;
    }

    var allExtras = await svc.CreateRentalService().GetExtrasAsync();
    var selected = allExtras.Where(e => dto.ExtraServiceIds.Contains(e.Id)).ToList();
    var quote = svc.CreateRentalService().PreviewQuote(v, cust, dto.PickupDate.Date, dto.PlannedReturnDate.Date, selected);
    return Results.Ok(quote);
}));

app.MapPost("/api/rentals", (CreateRentalDto dto, AppServices svc) => Handle(async () =>
{
    var r = await svc.CreateRentalService().StartRentalAsync(new CreateRentalRequest(
        dto.CustomerId,
        dto.VehicleId,
        dto.UserId > 0 ? dto.UserId : 1,
        dto.PickupDate.Date,
        dto.PlannedReturnDate.Date,
        dto.FuelOut,
        Enum.Parse<PaymentMethod>(dto.PaymentMethod, true),
        dto.ExtraServiceIds ?? new List<int>()));
    return Results.Ok(new { r.Id, r.TotalAmount });
}));

app.MapPost("/api/rentals/{id:int}/return", (int id, ReturnDto dto, AppServices svc) => Handle(async () =>
{
    var res = await svc.CreateRentalService().CompleteReturnAsync(
        id,
        dto.EndKm,
        dto.FuelIn,
        dto.ActualReturnDate.Date,
        Enum.Parse<PaymentMethod>(dto.PaymentMethod ?? "Card", true),
        dto.DamageDescription,
        dto.DamageCost,
        dto.AiDamageSummary);
    return Results.Ok(new { res.LateFee, res.FuelCharge, res.MaintenanceDue, TotalAmount = res.Rental.TotalAmount });
}));

// ---------------- RESERVATIONS ----------------
app.MapGet("/api/reservations", (AppServices svc) => Handle(async () =>
{
    var list = await svc.CreateReservationService().GetAllWithDetailsAsync();
    return Results.Ok(list.Select(r => new
    {
        r.Id,
        r.StartDate,
        r.EndDate,
        Status = r.Status.ToString(),
        CustomerName = r.Customer?.GetDisplayName() ?? "-",
        Plate = r.Vehicle?.Plate ?? "-",
        VehicleName = $"{r.Vehicle?.CarModel?.Brand?.Name} {r.Vehicle?.CarModel?.Name}".Trim(),
        PickupBranch = r.PickupBranch?.Name ?? "-",
        ReturnBranch = r.ReturnBranch?.Name ?? "-"
    }));
}));

app.MapPost("/api/reservations", (CreateReservationDto dto, AppServices svc) => Handle(async () =>
{
    var r = await svc.CreateReservationService().CreateAsync(
        dto.CustomerId, dto.VehicleId, dto.PickupBranchId, dto.ReturnBranchId, dto.StartDate.Date, dto.EndDate.Date);
    return Results.Ok(new { r.Id });
}));

app.MapPost("/api/reservations/{id:int}/cancel", (int id, AppServices svc) => Handle(async () =>
{
    await svc.CreateReservationService().CancelAsync(id);
    return Results.Ok();
}));

// ---------------- PAYMENTS ----------------
app.MapGet("/api/payments", (AppServices svc) => Handle(async () =>
{
    var list = await svc.CreatePaymentService().GetAllWithDetailsAsync();
    return Results.Ok(list.Select(p => new
    {
        p.Id,
        p.Date,
        p.Amount,
        Method = p.Method.ToString(),
        Type = p.Type.ToString(),
        CustomerName = p.Rental?.Customer?.GetDisplayName() ?? "-",
        VehicleInfo = p.Rental?.Vehicle != null
            ? $"{p.Rental.Vehicle.CarModel?.Brand?.Name} {p.Rental.Vehicle.CarModel?.Name} ({p.Rental.Vehicle.Plate})"
            : "-"
    }));
}));

// ---------------- MAINTENANCE ----------------
app.MapGet("/api/maintenance", (AppServices svc) => Handle(async () =>
{
    var list = await svc.CreateMaintenanceService().GetAllWithDetailsAsync();
    return Results.Ok(list.Select(m => new
    {
        m.Id,
        Plate = m.Vehicle?.Plate ?? "-",
        VehicleName = $"{m.Vehicle?.CarModel?.Brand?.Name} {m.Vehicle?.CarModel?.Name}".Trim(),
        m.Type,
        m.Description,
        m.StartDate,
        m.EndDate,
        m.Km,
        m.Cost
    }));
}));

app.MapPost("/api/maintenance", (StartMaintenanceDto dto, AppServices svc) => Handle(async () =>
{
    var m = await svc.CreateMaintenanceService().StartMaintenanceAsync(dto.VehicleId, dto.Type, dto.Description ?? "", dto.Cost);
    return Results.Ok(new { m.Id });
}));

app.MapPost("/api/maintenance/{id:int}/complete", (int id, AppServices svc) => Handle(async () =>
{
    await svc.CreateMaintenanceService().CompleteMaintenanceAsync(id);
    return Results.Ok();
}));

// ---------------- LOOKUPS ----------------
app.MapGet("/api/lookups", (AppServices svc) => Handle(async () =>
{
    var vSvc = svc.CreateVehicleService();
    var brands = await vSvc.GetBrandsAsync();
    var models = await vSvc.GetModelsAsync();
    var categories = await vSvc.GetCategoriesAsync();
    var branches = await vSvc.GetBranchesAsync();
    var extras = await svc.CreateRentalService().GetExtrasAsync();
    return Results.Ok(new
    {
        brands = brands.Select(b => new { b.Id, b.Name }),
        models = models.Select(m => new { m.Id, m.Name, m.BrandId, BrandName = brands.FirstOrDefault(b => b.Id == m.BrandId)?.Name ?? "-" }),
        categories = categories.Select(c => new { c.Id, c.Name, c.BaseDailyRate, c.DepositAmount, c.MinDriverAge, c.MinLicenseYears }),
        branches = branches.Select(b => new { b.Id, b.Name, b.City, b.Address, b.Phone }),
        extras = extras.Select(e => new { e.Id, e.Name, e.PricePerDay })
    });
}));

// ---------------- USERS (ADMIN) ----------------
app.MapGet("/api/users", (AppServices svc) => Handle(async () =>
{
    var users = await svc.CreateAuthService().GetAllUsersAsync();
    return Results.Ok(users.Select(u => new { u.Id, u.Username, u.FullName, Role = u.Role.ToString(), u.IsActive, u.CreatedAt }));
}));

app.MapPost("/api/users", (CreateUserDto dto, AppServices svc) => Handle(async () =>
{
    var u = await svc.CreateAuthService().CreateUserAsync(dto.Username, dto.Password, dto.FullName, Enum.Parse<UserRole>(dto.Role, true));
    return Results.Ok(new { u.Id });
}));

app.MapPost("/api/users/{id:int}/toggle", (int id, AppServices svc) => Handle(async () =>
{
    await svc.CreateAuthService().ToggleUserActiveAsync(id);
    return Results.Ok();
}));

// ---------------- AI ASSISTANT ----------------
app.MapPost("/api/ai/chat", (AiChatDto dto, AppServices svc, IAiService ai) => Handle(async () =>
{
    var avail = (await svc.CreateVehicleService().GetAllAsync())
        .Where(v => v.Status == VehicleStatus.Available).ToList();
    var resp = await ai.AskAssistantAsync(dto.Message, avail, dto.IsTurkish);
    var rec = avail.Where(v => resp.RecommendedVehicleIds.Contains(v.Id)).Select(MapVehicle).ToList();
    return Results.Ok(new { resp.ReplyText, resp.ProviderUsed, vehicles = rec });
}));

app.MapPost("/api/ai/search", (AiSearchDto dto, IAiService ai) => Handle(async () =>
{
    var filter = await ai.ParseFleetSearchAsync(dto.Query);
    return Results.Ok(filter);
}));

app.MapPost("/api/ai/damage", (AiDamageDto dto, IAiService ai) => Handle(async () =>
{
    var res = await ai.SummarizeDamageAsync(dto.Notes, dto.IsTurkish);
    return Results.Ok(res);
}));

app.MapPost("/api/ai/apikey", (AiKeyDto dto, IAiService ai) => Handle(() =>
{
    if (ai is CompositeAiService comp)
        comp.UpdateGeminiApiKey(dto.ApiKey);
    return Task.FromResult(Results.Ok(new { provider = ai.ProviderName }));
}));

app.Run();

// Request DTOs
record LoginDto(string Username, string Password);
record BlacklistDto(bool IsBlacklisted);
record VehicleSaveDto(int Id, string Plate, int CarModelId, int CategoryId, int BranchId, int Year, string Color, string FuelType, string Transmission, int Seats, int LuggageCount, int Mileage, decimal DailyPrice, string Status, DateTime? InsuranceExpiry, DateTime? InspectionExpiry);
record CustomerSaveDto(int Id, string Type, string FirstName, string LastName, string? CompanyName, string? TaxNumber, string NationalIdOrPassport, string Phone, string Email, DateTime BirthDate, string LicenseNumber, DateTime LicenseIssueDate, bool IsBlacklisted);
record QuoteDto(int VehicleId, int? CustomerId, DateTime PickupDate, DateTime PlannedReturnDate, List<int> ExtraServiceIds);
record CreateRentalDto(int CustomerId, int VehicleId, int UserId, DateTime PickupDate, DateTime PlannedReturnDate, int FuelOut, string PaymentMethod, List<int>? ExtraServiceIds);
record ReturnDto(int EndKm, int FuelIn, DateTime ActualReturnDate, string? PaymentMethod, string? DamageDescription, decimal DamageCost, string? AiDamageSummary);
record CreateReservationDto(int CustomerId, int VehicleId, int PickupBranchId, int ReturnBranchId, DateTime StartDate, DateTime EndDate);
record StartMaintenanceDto(int VehicleId, string Type, string? Description, decimal Cost);
record CreateUserDto(string Username, string Password, string FullName, string Role);
record AiChatDto(string Message, bool IsTurkish);
record AiSearchDto(string Query);
record AiDamageDto(string Notes, bool IsTurkish);
record AiKeyDto(string ApiKey);
