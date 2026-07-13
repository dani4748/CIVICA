# CIVICA

**CIVICA** ek ASP.NET Core MVC (.NET 8) based **civic issue reporting and management system** hai. Iska maqsad citizens ko apne area ke civic problems — jaise potholes, streetlights, garbage, water issues, noise complaints waghera — seedha concerned government department tak report karne ka aasaan zariya dena hai, aur us department ke workers/staff ko un complaints ko track, assign aur resolve karne mein madad karna hai.

## Project Overview

Civica ek 3-tarfa system hai:

- **Citizens** — koi bhi issue (photo, location, category ke sath) report kar sakte hain, apni complaint ka status track kar sakte hain, aur dusre logon ki reported issues ko upvote kar sakte hain (taake zyada important issues pehle solve hon).
- **Departments** — har department (e.g. Sanitation, Water, Roads) ka apna record hota hai jisme unke workers aur unhe assign hui reports hoti hain. Har department ka ek **Transparency Score** bhi calculate hota hai, jo unki performance (resolved vs pending reports) par based hai.
- **Workers (Field Staff)** — government field staff jo actual zameen par ja kar issues resolve karte hain. Reports unko manually ya automatically assign ki ja sakti hain.

## Key Features

- 📝 **Citizen Reports** — Title, description, category, location (lat/long support), photo upload, aur priority level ke sath complaint darj karna.
- 📊 **Status Tracking** — Har report ka lifecycle: `Submitted → UnderReview → Assigned → InProgress → Resolved/Rejected`, sath hi timeline-style updates (`ReportUpdate`).
- 👍 **Voting System** — Citizens duplicate/important issues ko upvote kar sakte hain (`ReportVote`).
- 🏢 **Department Management** — Departments ka CRUD, unki transparency score calculation.
- 👷 **Worker Management** — Workers ka CRUD, skills, availability status, aur completed-jobs count.
- 🤖 **Auto-Dispatch Service** — `DispatchService` automatically available aur skill-matching worker ko naye reports assign karta hai, aur unassigned reports periodically scan karta hai.
- 🔔 **Notifications** — `CivicNotificationService` ke zariye system notifications (naya report, status change, waghera) generate hoti hain.
- 🌐 **Gov Data Integration** — `GovDataService` external public API se civic alerts fetch karta hai.
- 🔌 **REST API** — `CivicaApiController` ke through basic API endpoints bhi available hain.

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core MVC (.NET 8) |
| Database | SQL Server (LocalDB) via Entity Framework Core 8 |
| ORM | EF Core (Code-First, `EnsureCreated` on startup) |
| Frontend | Razor Views (.cshtml) |
| JSON | Newtonsoft.Json |
| Session | Cookie-based session (30 min idle timeout) |

## Project Structure

```
CIVICA/
├── Controllers/
│   └── AllControllers.cs     → Home, Report, Department, Worker, CivicaApi controllers
├── Models/
│   └── AllModels.cs          → CivicReport, Department, Worker, ReportUpdate, ReportVote, CivicNotification
├── Services/
│   └── AllServices.cs        → DispatchService, GovDataService, CivicNotificationService
├── Data/
│   └── CivicaDbContext.cs    → EF Core DbContext
├── Views/
│   ├── Home/
│   ├── Report/               → Submit, Track, Index, Details, Edit, Delete
│   ├── Department/
│   ├── Worker/
│   └── Shared/
├── wwwroot/                  → static css/js assets
├── appsettings.json
└── Program.cs
```

## Database Models

- **CivicReport** — main complaint entity (title, description, category, location, status, priority, photo, citizen info, votes, department/worker links).
- **Department** — name, contact info, category, transparency score, linked reports & workers.
- **Worker** — field staff details, skills, availability, department link, assigned reports.
- **ReportUpdate** — status-change timeline entries for a report.
- **ReportVote** — tracks citizen votes (by IP) per report.
- **CivicNotification** — system-generated notifications.

## Getting Started

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- SQL Server LocalDB (ya koi bhi SQL Server instance)

### Setup

1. Repo clone/extract karein.
2. `appsettings.json` mein connection string check/update karein:
   ```json
   "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=CivicaDB;Trusted_Connection=True;MultipleActiveResultSets=true"
   ```
3. Project run karein:
   ```bash
   dotnet restore
   dotnet run
   ```
4. App start hote hi database automatically create ho jayega (`Database.EnsureCreated()` via `Program.cs`).
5. Browser mein `https://localhost:<port>` par app khulega, default route `Home/Index`.

## Status

Ye project active development mein hai — core reporting, dispatch, aur department/worker management modules implemented hain.

## License

Details ke liye `LICENSE.txt` file dekhein.
