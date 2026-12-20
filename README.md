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
- **Structured Logging** - Serilog writes readable console logs and daily rolling log files (`logs/gym-YYYYMMDD.log`, kept for 14 days), with enriched HTTP request logs (method, path, status code, elapsed time, authenticated user), structured business-event logs, and configurable levels.
- **Background Jobs & Email Notifications** - Hangfire runs recurring jobs on SQL Server storage: one automatically marks overdue subscriptions as `Expired`, and another finds subscriptions expiring soon and sends renewal reminder emails through SMTP (MailKit). Both jobs retry automatically on failure, and the Hangfire Dashboard is available to admins at `/hangfire`.

---

## Tech Stack

| Layer | Technology |
|--------|------------|
| Framework | ASP.NET Core MVC (.NET 8) |
| ORM | Entity Framework Core 8 |
| Database | SQL Server (LocalDB / SQL Server Express) |
| Authentication | ASP.NET Core Identity |
| Logging | Serilog (Console + rolling file sinks, request logging) |
| Background Jobs | Hangfire (SQL Server storage, recurring jobs, admin dashboard) |
| Email | MailKit (SMTP with STARTTLS) |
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
- **BLL** contains service interfaces and implementations with all business rules (subscription expiry, pagination, validation helpers). It also defines delivery-agnostic ports such as `IEmailService`, without depending on MailKit, Hangfire, or ASP.NET Core.
- **Web** is the presentation layer and composition root: controllers depend on BLL interfaces, views use dedicated view models, technical adapters live under `Infrastructure/` (mail, photos), and `Program.cs` wires up DI, Identity, Serilog, Hangfire, and startup migration/seeding.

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
└── Services/             # Business service interfaces (incl. IEmailService) and implementations

GymSystem.Web/
├── Controllers/          # Account, Dashboard, Members, Trainers, Classes, Attendance, Subscriptions, Home
├── ViewModels/           # Form, list, and page view models
├── Views/                # Razor views (Shared/_Layout, Account/Login, feature folders)
├── BackgroundJobs/       # Hangfire recurring jobs (expire overdue subscriptions, expiry reminders)
├── Configuration/        # Strongly-typed adapter settings (BackgroundJobSettings, EmailSettings)
├── Infrastructure/
│   ├── Email/            # SmtpEmailService (MailKit implementation of BLL IEmailService)
│   └── Photos/           # IPhotoService, PhotoService (wwwroot file storage)
├── Security/             # Admin-only Hangfire Dashboard authorization filter
├── wwwroot/              # CSS, JS, local Bootstrap/jQuery, uploaded images
├── logs/                 # Daily rolling log files (generated at runtime, git-ignored)
├── Program.cs            # DI, Identity, Serilog, Hangfire + request logging, migrate + seed on startup
├── appsettings.json      # Base configuration (LocalDB connection, Serilog, Hangfire, EmailSettings, SeedDemoData = false)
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
| `Serilog` | Log levels, sinks, templates, and rolling-file retention | Console + daily rolling file `logs/gym-.log` |
| `BackgroundJobs:ExpireOverdueCron` | Cron schedule for expiring overdue subscriptions | `5 0 * * *` (daily 00:05) |
| `BackgroundJobs:ReminderCron` | Cron schedule for subscription expiry reminders | `0 8 * * *` (daily 08:00) |
| `BackgroundJobs:ReminderDaysAhead` | How many days ahead counts as "expiring soon" | `3` |
| `EmailSettings:Enabled` | Turns real SMTP delivery on/off; when `false`, reminders are only logged | `false` |
| `EmailSettings:Host` / `Port` / `UseStartTls` | SMTP server settings | empty / `587` / `true` |
| `EmailSettings:UserName` / `Password` | SMTP credentials (set via user secrets or environment variables) | empty |
| `EmailSettings:FromEmail` / `FromName` | Sender address and display name | empty / `Gym Management` |

---

## Logging

Logging is configured through Serilog in `GymSystem.Web/appsettings.json`:

- **Console sink** — readable output for development (`[HH:mm:ss LEVEL] SourceContext: Message`).
- **File sink** — rolling daily files under `GymSystem.Web/logs/` (`gym-YYYYMMDD.log`), retained for 14 days with a 10 MB size limit per file. The `logs/` folder is git-ignored.
- **Request logging** — every MVC request logs method, path, status code, elapsed time, host, scheme, and the authenticated user when signed in. Static files are served before the middleware and are not logged; requests taking longer than 500 ms or returning 5xx are logged at Warning/Error.
- **Business events** — key actions such as creating/updating/deleting members, assigning subscriptions, attendance check-in/check-out, rejected photo uploads, and account lockouts are logged with structured properties (e.g. `MemberId`, `SubscriptionId`, `AttendanceId`).
- **Levels** — `Microsoft` logs are filtered at `Warning` (with host lifetime messages at `Information`), and EF Core SQL command logs at `Warning` to keep output focused.

---

## Background Jobs & Email

Hangfire is configured in `Program.cs` with **SQL Server storage in the same database** as the application. Its own tables are created automatically in a separate `HangFire` schema the first time the app starts, so no extra database or setup is required.

| Recurring Job ID | Schedule (default) | What it does |
|------------------|--------------------|--------------|
| `expire-overdue-subscriptions` | `5 0 * * *` (daily 00:05) | Marks every `Active` subscription whose `EndDate` is before today as `Expired` using a single `ExecuteUpdateAsync` statement. Idempotent: running it again updates 0 rows. |
| `subscription-expiry-reminders` | `0 8 * * *` (daily 08:00) | Finds active subscriptions ending within `ReminderDaysAhead` days and sends each member an HTML reminder email via MailKit/SMTP. A failure for one member is logged and does not stop the rest of the batch; when SMTP is disabled, each reminder is logged instead. |

- **Retries** - both jobs use `[AutomaticRetry(Attempts = 3)]` so transient failures (database/network hiccups) are retried by Hangfire.
- **Layering** - the BLL defines the `IEmailService` port (strings only, no MailKit dependency) and a dedicated `SubscriptionReminderDto`; the Web layer implements the port in `Infrastructure/Email/SmtpEmailService`, while jobs live in Web as entry points that call BLL services.
- **Dashboard** - the Hangfire Dashboard is served at `/hangfire` and protected by a custom authorization filter: only authenticated users in the `Admin` role can open it. Admins also get a **Background Jobs** link in the sidebar.
- **Schedule changes** - edit `BackgroundJobs:ExpireOverdueCron` / `BackgroundJobs:ReminderCron` / `BackgroundJobs:ReminderDaysAhead`. Recurring jobs are registered with `AddOrUpdate`, so changing config and restarting updates the schedules without duplicates.
- **SMTP configuration** - `EmailSettings` is disabled by default (`Enabled: false`) so the app runs without an email server. To enable real delivery, keep credentials out of source control:

```bash
dotnet user-secrets set "EmailSettings:Enabled" "true" --project GymSystem.Web
dotnet user-secrets set "EmailSettings:Host" "smtp.gmail.com" --project GymSystem.Web
dotnet user-secrets set "EmailSettings:Port" "587" --project GymSystem.Web
dotnet user-secrets set "EmailSettings:UserName" "you@gmail.com" --project GymSystem.Web
dotnet user-secrets set "EmailSettings:Password" "your-app-password" --project GymSystem.Web
dotnet user-secrets set "EmailSettings:FromEmail" "you@gmail.com" --project GymSystem.Web
```

In production/staging, use environment variables instead: `EmailSettings__Enabled`, `EmailSettings__Host`, `EmailSettings__Password`, etc.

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

- Real-time dashboard updates and live check-in notifications using SignalR
- Expanded role-based workflows (Admin, Receptionist, Trainer) with dedicated views
- Attendance and subscription reports export (CSV/PDF)
