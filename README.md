# DriveNova — Rent a Car Automation System

A modern, bilingual (**English / Turkish**) Windows desktop **Rent a Car Automation** built with **C# (.NET 8)**, **DevExpress WinForms (26.1)**, **Entity Framework Core 8 (SQL Server LocalDB)**, and **AI integration** (Google Gemini + Ollama Local + Deterministic Offline Engine) using a clean **5-Layer OOP Architecture**.

---

## Key Features

- **Showroom Fleet & Vehicle Management (`TileView` + `GridView`)**:
  - 3-car-per-row dark-studio showroom cards with 18 unique 1-to-1 vehicle photos across 9 brands (**Audi, BMW, Fiat, Honda, Lamborghini, Mercedes-Benz, Suzuki, Toyota, Volkswagen**).
  - Live category chips, brand chips, Automatic/Available toggles, instant search, and **✨ AI Natural-Language Search**.
- **5-Step New Rental Wizard (`StepProgressBar` + `NavigationFrame`)**:
  - Live polymorphic **Strategy Pattern** pricing (`Standard`, `Weekend +15%`, `Long-Term 7+ days -15%`) + **Corporate Customer -15% discount**.
  - Enforces all 7 core business rules (date validation, blacklist blocking, maintenance blocking, minimum driver age, minimum license years, double-booking overlap prevention, atomic vehicle status update).
- **Vehicle Return & AI Damage Inspection**:
  - Automatic overdue highlighting, **1.5× daily late fee** calculation, fuel level slider with missing-fuel charge, **AI Damage Summary & Cost Estimator**, and automatic **10,000 km periodic maintenance** alert.
- **Reservations Timeline (`SchedulerControl`)**:
  - Resource-grouped timeline by vehicle with drag-and-drop rescheduling and automatic overlap validation.
- **DevExpress `XtraReports` PDF Reporting (`DocumentViewer`)**:
  - **Official Rental Contract & Invoice** (bilingual EN/TR, live currency, terms & conditions, dual signature blocks).
  - **Executive Monthly Revenue & Fleet Utilization Report** with 6-month revenue breakdown and category averages.
  - One-click **Export to PDF** and **Print**.
- **AI Assistant (`RentACar.AI`)**:
  - Polymorphic `IAiService` fallback chain: **Gemini Cloud → Ollama Local → DriveNova Smart Engine (Offline)**.
  - Interactive chat with clickable recommended vehicle cards (`RENT NOW` jumps directly into the Rental Wizard).
- **Modern UI & Personalization**:
  - **Carbon Fibre Black & Royal Red** default theme + 3 additional live-switchable presets (*Royal Purple & Gold*, *Midnight Blue & Amber*, *Emerald & Yellow*) and **Dark / Light** mode toggle.
  - **Live English ⇄ Turkish** localization (zero restart required).
  - **Live `₺ TRY ⇄ $ USD`** currency switcher across all cards, grids, charts, wizards, and PDF reports.
  - **120Hz smooth animations** (`winmm.dll` `timeBeginPeriod(1)` + shared `Stopwatch` delta-time loop).

---

## 5-Layer Architecture

```text
RentACar.slnx
├── RentACar.Entities     # Domain models, enums, BaseEntity, abstract Customer (TPH)
├── RentACar.DataAccess   # AppDbContext, EF Core Migrations, Generic & Specialized Repositories, DbSeeder
├── RentACar.Business     # Services, Strategy Pricing, Custom Exceptions, Business Rules & Events
├── RentACar.AI           # IAiService, GeminiAiService, OllamaAiService, OfflineSmartAiService, CompositeAiService
└── RentACar.UI           # DevExpress WinForms UI, Themes, Localization, Currency, XtraReports
```

> Strict layering rule: `RentACar.UI` never references `RentACar.DataAccess` or `AppDbContext` directly.

---

## Database Schema (14 Domain Tables)

```mermaid
erDiagram
    Users ||--o{ Rentals : creates
    Branches ||--o{ Vehicles : houses
    Brands ||--o{ CarModels : owns
    CarModels ||--o{ Vehicles : defines
    Categories ||--o{ Vehicles : classifies
    Customers ||--o{ Reservations : books
    Customers ||--o{ Rentals : rents
    Vehicles ||--o{ Reservations : reserved_in
    Vehicles ||--o{ Rentals : rented_in
    Vehicles ||--o{ Maintenances : serviced_in
    Rentals ||--o{ Payments : paid_by
    Rentals ||--o{ DamageReports : inspected_with
    Rentals ||--o{ RentalExtras : includes
    ExtraServices ||--o{ RentalExtras : linked_to
```

---

## OOP Principles Demonstrated

| OOP Principle | Implementation in DriveNova |
|---|---|
| **Encapsulation** | `Vehicle` validates `Plate`, `DailyPrice`, `Mileage` in setters; `AppDbContext` is hidden behind repositories and `AppServices` |
| **Inheritance** | All 14 entities inherit `BaseEntity` (`Id`, `CreatedAt`, `UpdatedAt`); `IndividualCustomer` & `CorporateCustomer` inherit abstract `Customer` (EF Core TPH); all CRUD screens inherit `BaseCrudControl` |
| **Polymorphism** | `Customer.GetDiscountRate()` (`0%` vs `15%`); `IPricingStrategy` (`Standard`, `Weekend`, `LongTerm`); `IAiService` (`Gemini`, `Ollama`, `Offline`, `Composite`); `ILocalizable.ApplyLanguage()` |
| **Abstraction** | `abstract class Customer`, `abstract class BaseCrudControl`, `IRepository<T>`, `IVehicleService`, `IRentalService`, `IPricingStrategy`, `IAiService` |
| **Design Patterns** | Repository Pattern, Strategy Pattern + Factory (`PricingStrategyFactory`), Singleton (`LanguageManager`, `AppCurrency`), Composite/Chain of Responsibility (`CompositeAiService`), Observer/Events (`RentalCompleted`, `LanguageChanged`, `ThemeChanged`, `CurrencyChanged`) |

---

## Getting Started

### Prerequisites
- Windows 10/11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server Express LocalDB](https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb) (`(localdb)\MSSQLLocalDB`)
- DevExpress WinForms `26.1.7` (local NuGet feed or DevExpress NuGet feed)

### Setup & Run
1. Clone the repository:
   ```bash
   git clone https://github.com/Shuja-2406/RentACar-Automation.git
   cd RentACar-Automation
   ```
2. Copy the example configuration file (secrets are git-ignored):
   ```powershell
   Copy-Item RentACar.UI\appsettings.example.json RentACar.UI\appsettings.json
   ```
   *(Optional: add a Google Gemini API key in `appsettings.json`. Without a key, the app seamlessly uses Ollama Local or the built-in Offline Smart AI Engine.)*
3. Build and run:
   ```powershell
   dotnet build RentACar.slnx
   dotnet run --project RentACar.UI
   ```
   On first startup, `DatabaseBootstrapper` automatically applies EF Core migrations and seeds sample data (30 vehicles, 16 customers, 50 rentals, 50 payments, reservations, and maintenance records).

### Default Demo Accounts

| Role | Username | Password |
|---|---|---|
| **Admin** | `Shuja06` | `admin123` |
| **Staff** | `staff` | `staff123` |

---

## AI Usage Disclosure
During development, AI coding assistance was used for architecture planning, boilerplate generation, UI styling/animations, and generating studio vehicle imagery. All business logic, database schema, OOP design, and integration were reviewed, tested, and verified by the author.
