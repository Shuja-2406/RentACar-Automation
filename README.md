# DriveNova — Rent a Car Automation

> **Nesne Tabanli Programlama (2. Sinif) — Donem Projesi**  
> C# (.NET 8) Windows Forms desktop application using **DevExpress 26.1**, **Entity Framework Core 8 (SQL Server LocalDB)**, and **AI integration (Gemini / Ollama)** with live **English / Turkish** switching.

## Architecture (5-Layer Solution)
- `RentACar.Entities` — Domain models (`BaseEntity`, `Customer` TPH hierarchy, `Vehicle`, `Rental`, `Reservation`, `Payment`, etc.) and enums
- `RentACar.DataAccess` — `AppDbContext`, Fluent API configuration, EF Core Migrations, `DbSeeder`, Repositories
- `RentACar.Business` — Services, business rules, `IPricingStrategy` (Strategy pattern), custom exceptions
- `RentACar.AI` — `IAiService` (`GeminiAiService`, `OllamaAiService`)
- `RentACar.UI` — DevExpress WinForms UI (`FluentDesignForm`, `GridControl`, `SchedulerControl`, `XtraReports`)

## Setup
1. Copy `RentACar.UI/appsettings.example.json` to `RentACar.UI/appsettings.json` (git-ignored) and set your `GEMINI_API_KEY`.
2. Open `RentACar.slnx` in Visual Studio 2026 and press **F5** (the database migrates and seeds automatically on first run).
3. Default accounts: `admin` / `admin123` (Admin) and `staff` / `staff123` (Employee).
