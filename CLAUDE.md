# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

康田簽到系統 (Kangti Attendance System) — a card swipe-based student attendance tracking system with LINE messaging notifications for parents. Built on ASP.NET Core 8.0 MVC with SQLite via Entity Framework Core.

## Commands

```bash
# Build
dotnet build

# Run (HTTP on port 5238)
dotnet run --project 康田簽到系統 --launch-profile http

# Run (HTTPS on port 7275)
dotnet run --project 康田簽到系統 --launch-profile https

# Publish
dotnet publish -c Release
```

No test project exists. No linter is configured beyond standard C# conventions.

The SQLite database (`attendance.db`) is created automatically in the project root on first run via `EnsureCreated()`.

## Architecture

**MVC + API hybrid** — the app serves both Razor view pages and JSON API endpoints from the same application.

### Controllers

| Controller | Purpose |
|---|---|
| `AttendanceController` | Razor UI + `/Attendance/Swipe` POST endpoint; determines check-in vs. check-out by querying last record for the student |
| `StudentsController` | Full CRUD Razor pages for managing students |
| `LineWebhookController` | Receives LINE bot webhook events at `/api/line/webhook`; verifies HMACSHA256 signature; echo-replies to messages |
| `LineApiController` | Push/multicast/broadcast message APIs; user profile lookup |
| `HomeController` | Not used as default; routing goes to Attendance |

### Models

- **Student** — `Id`, `CardId` (swipe card), `Name`, `ParentLineToken`
- **Attendance** — `Id`, `StudentId`, `Timestamp`, `IsCheckIn` (bool)
- **AppDbContext** — EF Core context; `DbSet<Student>` + `DbSet<Attendance>`

### Services

- `ILineNotifier` / `LineNotifier` — sends LINE Notify messages via HTTP to parent tokens on attendance events

### Configuration

LINE API credentials (`ChannelId`, `ChannelSecret`, `ChannelAccessToken`) are stored in `appsettings.json`. For local development, prefer moving these to [.NET User Secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets):

```bash
dotnet user-secrets init --project 康田簽到系統
dotnet user-secrets set "Line:ChannelSecret" "<value>" --project 康田簽到系統
dotnet user-secrets set "Line:ChannelAccessToken" "<value>" --project 康田簽到系統
```

### Key Flows

1. **Attendance swipe** → `AttendanceController.Swipe(cardId)` → looks up student by `CardId` → checks last `Attendance` record to toggle check-in/check-out → saves new `Attendance` → calls `LineNotifier` to push parent notification
2. **LINE webhook** → signature verified with `ChannelSecret` → parses events → echo-replies text messages
