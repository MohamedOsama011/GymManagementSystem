# Gym Management System

A gym management web application built with **ASP.NET Core 8 MVC**, **Entity Framework Core**, and **SQL Server**. It gives gym administrators a single dashboard to manage members, trainers, classes, subscriptions, and daily attendance.

---

## Features

- **Dashboard** — live KPIs (total members, active subscriptions, today's check-ins, total classes), a list of subscriptions expiring within 7 days, and today's attendance snapshot.
- **Members** — search by name, email, phone, or member ID; paginated list; create/edit/delete with optional profile photo upload; duplicate-email and date-of-birth validation; automatic effective subscription status; trainer assignment.
- **Trainers** — manage trainers, specialties, and profile photos; weekly workload is calculated from real scheduled classes; deletion is blocked while members or classes are still assigned.
- **Classes** — schedule classes, assign trainers and categories, manage capacity, view details, and enroll/unenroll members; start/end time validation.
- **Attendance** — check members in and out, prevent duplicate open check-ins, filter records by date range or member, and view per-member attendance history with statistics.
- **Subscriptions** — paginated subscription history, expiring-soon view, and assigning a new plan (which automatically expires the previous active subscription). Status is computed from the end date so expired memberships never appear active.
- **Authentication & Authorization** — ASP.NET Core Identity with role-based access (`Admin`), lockout after repeated failed sign-ins, and role-aware sidebar navigation.
- **Photo Uploads** — JPG, PNG, and WebP uploads validated by file signature (magic bytes), size limit (2 MB), and safe deletion restricted to `wwwroot`.
- **Automatic migration & seeding** — pending EF Core migrations are applied on startup, followed by roles, the admin account, lookup data, and optional demo data.

---

## Tech Stack

| Layer | Technology |
|--------|------------|
| Framework | ASP.NET Core MVC (.NET 8) |
| ORM | Entity Framework Core 8 |
| Database | SQL Server (LocalDB / SQL Server Express) |
| Authentication | ASP.NET Core Identity |
| Frontend | Razor views, Bootstrap 5, Bootstrap Icons, jQuery Validation |
| Fonts | Lexend & Manrope (Google Fonts) |

---

## Architecture

The solution follows a 4-layer architecture with a clean separation of concerns:

```
GymManagementSystem.sln
├── GymSystem.Models      # Entities and DTOs
├── GymSystem.DAL         # EF Core DbContext, migrations, repositories, Unit of Work, DbSeeder
├── GymSystem.BLL         # Business logic services and service interfaces
└── GymSystem.Web         # MVC controllers, views, view models, photo service, configuration
```

- **Models** contains only domain entities and data-transfer objects.
- **DAL** owns persistence: `AppDbContext`, migrations, generic and specialized repositories, and the Unit of Work.
- **BLL** contains service interfaces and implementations with all business rules (subscription expiry, pagination, validation helpers).
- **Web** is the presentation layer: controllers depend on BLL interfaces, views use dedicated view models, and `Program.cs` wires up DI, Identity, and startup migration/seeding.

---

## Project Structure

```
GymSystem.Models/
├── Entities/             # Member, Trainer, GymClass, Subscription, AttendanceRecord, ...
└── DTOs/                 # MemberDTO, TrainerDto, PagedResultDto, DashboardDto, ...

GymSystem.DAL/
├── Data/                 # AppDbContext, DbSeeder
├── Migrations/           # EF Core migrations
├── Repositories/         # GenericRepository + entity repositories (interfaces & implementations)
└── UnitOfWork/           # IUnitOfWork and implementation

GymSystem.BLL/
└── Services/             # Interfaces and implementations for each feature

GymSystem.Web/
├── Controllers/          # Account, Dashboard, Members, Trainers, Classes, Attendance, Subscriptions, Home
├── ViewModels/           # Form, list, and page view models
├── Views/                # Razor views (Shared/_Layout, Account/Login, feature folders)
├── Services/             # PhotoService
├── wwwroot/              # CSS, JS, local Bootstrap/jQuery, uploaded images
├── Program.cs            # DI, Identity, cookie config, migrate + seed on startup
├── appsettings.json      # Base configuration (LocalDB connection, SeedDemoData = false)
└── appsettings.Development.json  # Development admin credentials + demo seeding
```

---

## Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (or newer SDK targeting `net8.0`)
- SQL Server LocalDB (installed with Visual Studio) **or** SQL Server Express

### 1. Clone the repository

```bash
git clone https://github.com/MohamedOsama011/GymManagementSystem.git
cd GymManagementSystem
```

### 2. Configure the database

The default connection string in `GymSystem.Web/appsettings.json` uses LocalDB:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=GymManagementDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
}
```

If you use SQL Server Express or another instance, override it with user secrets (recommended, keeps credentials out of source control):

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\\SQLEXPRESS;Database=GymManagementDB;Trusted_Connection=True;TrustServerCertificate=True" --project GymSystem.Web
```

> On startup the app runs `Database.MigrateAsync()` automatically, so you don't need to run `dotnet ef database update` manually.

### 3. Run the application

```bash
dotnet restore
dotnet build
dotnet run --project GymSystem.Web
```

Then open the URL shown in the console (see `GymSystem.Web/Properties/launchSettings.json`).

---

## Demo Credentials

In the **Development** environment an admin user is seeded from configuration:

| Email | Password |
|-------|----------|
| `admin@gym.com` | `Admin@1234` |

These values come from the `SeedAdmin` section in `GymSystem.Web/appsettings.Development.json`. In other environments, set them via user secrets / environment variables (`SeedAdmin__Email`, `SeedAdmin__Password`); if they are missing, admin seeding is skipped safely.

### Demo Data

`appsettings.Development.json` sets `SeedDemoData: true`, which seeds a realistic dataset **only when the Trainers and Members tables are empty**:

- 4 trainers with specialties and profile photos
- 12 members (some with profile photos)
- 4 membership plans and 6 class categories
- 9 classes (past, today, and upcoming)
- Class enrollments across classes
- Subscriptions in three states: active, expiring within 7 days, and expired
- Attendance records for today plus the previous 12 days

Set `SeedDemoData` to `false` (or leave it unset in `appsettings.json`) to start with an empty gym.

---

## Configuration Reference

| Key | Purpose | Default (base) |
|-----|---------|----------------|
| `ConnectionStrings:DefaultConnection` | SQL Server connection string | LocalDB `GymManagementDB` |
| `SeedAdmin:Email` / `SeedAdmin:Password` | Admin account created on first run | Not set in base; demo creds in Development |
| `SeedDemoData` | Seed sample gym data when database is empty | `false` (`true` in Development) |

---

## Screenshots

### Dashboard
![Dashboard](docs/screenshots/dashboard.png)

### Sign in
![Sign in](docs/screenshots/login.png)

### Members
![Members](docs/screenshots/members.png)

### Trainers
![Trainers](docs/screenshots/trainers.png)

### Classes
![Classes](docs/screenshots/classes.png)

### Attendance
![Attendance](docs/screenshots/attendance.png)

### Subscriptions
![Subscriptions](docs/screenshots/subscriptions.png)

> The screenshots above were captured from the seeded demo data (`SeedDemoData: true` in the Development environment).

---

## Future Improvements

- Automated unit and integration tests (xUnit) for services and repositories
- Trainer role login: dedicated trainer portal using the existing `Trainer` role
- Subscription renewal reminders and email notifications
- Attendance reports export (CSV/PDF)
- Docker Compose setup for SQL Server + app
- CI pipeline with build, tests, and code analysis
