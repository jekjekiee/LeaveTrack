# LeaveTrack — Employee Leave and Overtime Management System

An ASP.NET Core 8 MVC web application with MySQL storage, built as a final
project demonstrating the MVC pattern, CRUD operations, authentication and a
rule-based SmartReview assistant.

## Stack

- ASP.NET Core 8 · MVC · C# 12
- Entity Framework Core with the Pomelo MySQL provider
- MySQL 8 / MariaDB 10.11
- Razor views, Bootstrap 5, custom CSS, AJAX
- xUnit for unit tests

## Project layout

```
LeaveManagement.csproj          MVC web application
LeaveManagement.sln            Solution (web app + tests)
Models/                        Entities and view models
Controllers/                   One controller per feature
Views/                         Razor views grouped by controller
Services/                      Password hashing, review assistant, helpers
Data/                          DbContext, seeder, server-version resolver
wwwroot/                       Static assets (CSS, JS, Bootstrap)
tests/                         xUnit test project
database/schema.sql            MySQL schema (generated from the live app)
TESTING.md                     Test cases and results
```

## Prerequisites

- .NET 8 SDK
- MySQL 8 (or MariaDB 10.11) running locally
- Optional: Visual Studio 2022 or VS Code with the C# extension

## Setup

1. Create a MySQL user/database or use the `root` account.
2. Edit `appsettings.json` (or set environment variables) with your connection
   string:

   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=localhost;Port=3306;Database=leave_management;User=root;Password=;"
   }
   ```

3. Run the application:

   ```sh
   dotnet run
   ```

   On first run the application creates the `leave_management` database and all
   tables, then seeds departments, employees, leave types, balances and sample
   requests.

4. Open the URL printed in the console. The default is `http://localhost:3000`
   (configured in `appsettings.json` via `Urls`).

## Demo accounts

All accounts use the password `Password123!`.

| Username | Role | Department |
| --- | --- | --- |
| admin | Administrator | Human Resources |
| maria.santos | Manager | Information Technology |
| carlo.mendoza | Manager | Finance |
| mark.villanueva | Manager | Operations |
| bianca.cruz | Manager | Sales |
| juan.delacruz | Employee | Information Technology |
| rico.navarro | Employee | Information Technology |
| ana.reyes | Employee | Human Resources |
| elena.bautista | Employee | Human Resources |
| liza.fernandez | Employee | Finance |
| grace.lim | Employee | Operations |
| paolo.garcia | Employee | Sales |

## Features

- **Authentication** — cookie-based sign in with PBKDF2 password hashing and
  role-based authorisation (Employee, Manager, Administrator).
- **Employee management** — CRUD for profiles, departments and leave types.
- **Leave management** — filing, yearly credits, automatic balance deduction on
  approval, working-day calculation (weekends excluded).
- **Overtime and undertime** — filing with date, duration and reason.
- **Request approval** — managers and administrators approve or reject with
  remarks; employees see only their own filings.
- **Request tracking** — statuses (Pending, Approved, Rejected) and full history.
- **AJAX** — live dashboard review queue with inline approve/reject, live
  employee search, on-demand SmartReview advice, leave-balance hints and a
  working-day preview on the leave form.
- **SmartReview** — a transparent, rule-based decision-support assistant that
  scores balance, calendar clashes, notice and reason quality and suggests a
  decision with its reasoning. The final decision always stays with the reviewer.

## Testing

```sh
dotnet test
```

See `TESTING.md` for the documented test cases. All 23 unit tests pass.

## Database

The schema is created automatically by Entity Framework Core on first run.
`database/schema.sql` contains the generated MySQL DDL for reference, including
primary keys, foreign keys and unique indexes.

## Notes

- The application runs on HTTP by default; set `ASPNETCORE_URLS` to change the
  port.
- Delete a user account only when it has no request history; otherwise set the
  account to inactive so the audit trail is preserved.
- `Cookies:AllowCrossSite` can be set to `true` when the app is embedded in a
  cross-site preview frame.
