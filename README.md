# SafeReturn — Alzheimer's Missing Person Alert System

ASP.NET Core MVC app for caregivers, volunteers, authorities, and the public to report and respond to missing persons with Alzheimer's.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [MySQL 8.0](https://dev.mysql.com/downloads/mysql/) running locally (Homebrew, Docker, or installer)
- Git

## Local setup

### 1. Clone and restore

```bash
git clone <repo-url>
cd alzheimer-alert-system-
dotnet restore
```

### 2. Create the database

Create an empty MySQL database (tables are applied by migrations on startup):

```sql
CREATE DATABASE alzheimer_alert_system_db CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
```

### 3. Configure environment

Copy the examples and edit for your machine:

```bash
cp .env.example .env
cp appsettings.Development.json.example appsettings.Development.json
```

**`.env`** — connection string (required). Local example with Homebrew MySQL and no root password:

```env
ConnectionStrings__DefaultConnection=Server=localhost;Port=3306;Database=alzheimer_alert_system_db;User=root;Password=;SslMode=None;AllowPublicKeyRetrieval=True;
```

Leave all `AWS__*` variables unset (or commented out) to store uploaded photos under `wwwroot/uploads`.

**`appsettings.Development.json`** — seed users (recommended for local demo accounts):

| Role       | Email                         | Password (example) |
|------------|-------------------------------|--------------------|
| Authority  | `admin@safereturn.local`      | `ChangeMe_Admin1`  |
| Caregiver  | `caregiver@safereturn.local`  | `ChangeMe_Care1`   |
| Volunteer  | `volunteer@safereturn.local`  | `ChangeMe_Vol1`    |

Change these passwords before any shared or production use. If a seed password is empty, that user is not created.

### 4. Run

```bash
dotnet watch run
```

Or without hot reload:

```bash
dotnet run
```

On startup the app:

1. Loads `.env` into the process environment
2. Applies EF Core migrations (`MigrateAsync`)
3. Seeds roles, demo users, and sample data when seed passwords are set

Open **http://localhost:5103** (HTTPS profile also uses **https://localhost:7005**).

## Roles and areas

| Role       | Area route        | Notes                                      |
|------------|-------------------|--------------------------------------------|
| Caregiver  | `/Caregiver`      | Patients, missing reports, case timeline   |
| Volunteer  | `/Volunteer`      | Alerts, sightings, “I'm searching”         |
| Authority  | `/Authority`      | Approvals, users, articles, analytics      |
| Public     | `/` (anonymous)   | Alerts, search, found reports, awareness   |

Self-registration is only for Caregiver and Volunteer. Authority accounts come from seed or admin.

## Optional: S3 photo storage

By default photos go to `wwwroot/uploads`. To use S3 instead, set in `.env`:

```env
AWS__Region=us-east-1
AWS__BucketName=YOUR_BUCKET_NAME
AWS__AccessKey=...
AWS__SecretKey=...
AWS__SessionToken=...   # if using temporary credentials
```

If `AWS__BucketName` is set, the app uses S3; otherwise it uses local disk.

## Common issues

| Symptom | Fix |
|---------|-----|
| Connection refused / can't connect to MySQL | Confirm MySQL is running and the connection string host/port/user/password match |
| Auth plugin / public key errors | Keep `SslMode=None;AllowPublicKeyRetrieval=True` for local MySQL |
| No demo login works | Ensure `appsettings.Development.json` exists and seed passwords are non-empty |
| Photos missing after restart with S3 unset | Check `wwwroot/uploads` exists and is writable |

## Project layout

```
Areas/          Caregiver, Volunteer, Authority, Public UI
Controllers/    Shared account/home controllers
Services/       Business logic
Repositories/   EF data access
Data/           DbContext, migrations seed (DbInitializer)
Models/         Entities
ViewModels/     View-bound models
wwwroot/        Static assets and local uploads
```

## Tech stack

- ASP.NET Core MVC (.NET 10)
- Entity Framework Core + Pomelo MySQL
- ASP.NET Core Identity (roles)
- Optional AWS S3 for file storage
