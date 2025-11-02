# MCBA: Internet Banking Application using C#
* This project was developed by me as part of university coursework. The original repository exists within the official Assignment 2 structure for the C# Internet Banking application.
* GitHub URL: https://github.com/Sruthy2020/MCBA-Banking-Application

---

## Table of Contents
- [Prerequisites](#prerequisites)
- [Quick Start](#quick-start)
- [Ports](#ports)
- [Database & EF Core](#database--ef-core)
- [Initial Data Seeding](#initial-data-seeding)
- [Customer Website Features](#customer-website-features)
- [BillPay Scheduling & Persistence](#billpay-scheduling--persistence)
- [Admin API](#admin-api)
- [Admin Portal](#admin-portal)
- [Validation & Format Constraints](#validation--format-constraints)
- [Unit Testing](#unit-testing)
- [Branches & Trello](#branches--trello)
- [Project Structure](#project-structure)
- [Why Four Projects](#why-four-projects)
- [SQL Usage Justification](#sql-usage-justification)

---

## Prerequisites
- .NET 9 SDK
- Azure SQL Database
- EF Core CLI  
  `dotnet tool update --global dotnet-ef`

---

## Quick Start

### 1) Build (restores packages)
- dotnet build MCBA.Web/MCBA.Web.csproj
- dotnet build MCBA.Infrastructure/MCBA.Infrastructure.csproj


### 2) Apply migrations (Code-First)
- dotnet ef database update -p MCBA.Infrastructure -s MCBA.Web


### 3) Run the apps (recommended: 3 terminals)
- dotnet run --project MCBA.Web
- dotnet run --project MCBA.Admin.Web
- dotnet run --project MCBA.AdminApi


### 4) Run tests
- dotnet test ./MCBA.Tests/MCBA.Tests.csproj


### 5) Optional: collect coverage
- dotnet test ./MCBA.Tests/MCBA.Tests.csproj
--collect:"XPlat Code Coverage"
-- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Format=cobertura


#### Coverage is saved under:
- ./MCBA.Tests/TestResults/<guid>/coverage.cobertura.xml


---

## Ports
| Application       | URL                  |
|-------------------|----------------------|
| Customer Website  | http://localhost:5000 |
| Admin Portal      | http://localhost:5052 |
| Admin Web API     | http://localhost:5053 |

---

## Database & EF Core
- EF Core Code-First is used.
- Entities are configured in `MCBA.Infrastructure`.
- Migrations live in `MCBA.Infrastructure/Migrations`.

Tables implemented (as per spec)【see Assignment Specification p5–8】:contentReference[oaicite:0]{index=0}:
- Customer
- Login
- Account
- Transaction
- BillPay
- Payee

---

## Initial Data Seeding
On first launch:
- If `Customer` table is empty
- HTTP GET is issued to the provided web service: seeding link given for the assignment..
- JSON is deserialized using generics
- All imported transactions are treated as **Deposits**
- Account balance = sum of imported transactions

This runs **once only**.

* Add the Connection String (appsettings.json)

Before running the solution, ensure your MCBA.Web/appsettings.json contains a valid connection string pointing to your Azure SQL Database:
```
{
  "ConnectionStrings": {
    "McbaDb": "Server=your-server-name.database.windows.net;Database=your-db-name;User Id=your-username;Password=your-password;TrustServerCertificate=True;"
  }
}
```

Replace your-server-name, your-db-name, your-username, and your-password with your actual Azure SQL values.
---

## Customer Website Features (MCBA.Web)
Implements required tasks (Part 1)

- Login / Logout (session-backed)
- Dashboard showing balances across all owned accounts
- Deposit
- Withdraw
- Transfer (internal & external)
- Confirmation screens before committing
- Transaction comments
- My Statements
  - Shows running balance
  - 4 per page pagination
  - Pretty timestamp (DD/MM/YYYY hh:mm AM/PM)
- My Profile
  - View + edit
  - Independent password change

---

## My Statements
Pagination always shows **4** per page as required.


---

## BillPay Scheduling & Persistence (Part 2)
Implements scheduled payments as required
- Create one-off or monthly schedules
- Cancel scheduled entries
- On startup:
  - Immediately processes any overdue payments
- If insufficient funds:
  - Marked Failed
  - User sees error on BillPay page
  - Retry / Cancel options provided
- Persistent: survives server restarts
- Blocked bills:
  - Are skipped while blocked
  - Only Admin can unblock

**No service charge** is applied to BillPay (per spec).

---

## Admin API (MCBA.AdminApi)
Implements Part 3 requirements

Exposed endpoints:
### Payees
- GET /api/payees (postcode filter available)
- GET /api/payees/{id}
- PUT /api/payees/{id}

### BillPays
- GET /api/billpays (optional blocked filter)
- GET /api/billpays/{id}
- POST /api/billpays/{id}/block
- POST /api/billpays/{id}/unblock

Repository Pattern used:
- `IPayeeRepository`
- `IBillPayRepository`

---

## Admin Portal (MCBA.Admin.Web)
Implements admin-side requirements:
- Login (admin/admin, not stored in DB)
- Edit Payee details
- Filter Payees by postcode
- Block/unblock scheduled payments
- Data is retrieved exclusively via the Admin API

Portal contains **minimal logic**, as required.

---

## Validation & Format Constraints
All server-side validation is implemented per field rules:

- TFN `XXX XXX XXX`
- State `NSW`, `VIC`, etc
- Mobile `04XX XXX XXX`
- Payee phone `(0X) XXXX XXXX`
- Postcode 4 digits
- Positive amounts
- Comments ≤ 30 chars

DataAnnotations + custom validators are used.

---

## Unit Testing (Part 4)
Scope:
- Controllers (Customer + Admin.Web + AdminApi)
- Services:
  - LoginService
  - StatementService
  - TransactionService
  - BillPayScheduler
- Repositories
- Filters (authorize attributes)
- ViewModels validation rules
- Background processing (one-off + monthly scheduling)

Testing conventions:
- AAA (Arrange, Act, Assert)
- Theories used to reduce duplication
- Moq for isolation
- FluentAssertions

Tests run with:
- dotnet test


---

## Branches & Trello
Branch names:(THESE ARE IN ORGINAL COURSE REPOSITORY)
`main`, `test`, `billpay`, `profile`, `home`, `admin`, `deposit`, `setup-env`, `statements`, `transfer`, `withdraw`

Branch policy:
- Each feature lives in its own branch
- Merged into `main` when completed
- Commit messages concise & meaningful

Trello:
- ≥ 8 screenshots included under `/Trello`
- Filenames follow required `YYYY-MM-DD[-HH-mm].png` format

---

## Project Structure
- MCBA.Web ← Customer site, business logic, UI
- MCBA.Admin.Web ← Admin portal (views/controllers)
- MCBA.AdminApi ← Thin REST API over database
- MCBA.Infrastructure ← EF Core models, DbContext, migrations
- MCBA.Tests ← Unit tests


---

## Why Four Projects
Separates concerns:

### MCBA.Web
- Business rules (fees, min balances, scheduling)
- Customer-facing UI

### MCBA.Infrastructure
- Database schema
- Migrations
- Entities & mapping

### MCBA.AdminApi
- Clean backend surface for admin
- Repository pattern

### MCBA.Admin.Web
- Thin UI, uses HttpClient to talk to API

This mirrors real enterprise separation and maintains testability.

---

## SQL Usage Justification
No raw SQL is used except what EF Core generates.  

---


