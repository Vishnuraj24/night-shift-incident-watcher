# Architecture: Overnight Incident Watcher

## 1. Overview
The **Overnight Incident Watcher** is an autonomous .NET 8 observability and self-healing system designed for the WeMakeDevs Night Shift challenge. It runs unattended for 6+ hours during overnight deployment windows, monitors system health by tailing error logs, persists crash-safe atomic JSON checkpoints, triggers automated Tirion/SonarQube checks with retry/backoff, and performs pull-the-plug recovery without data loss or duplicate incident processing.

### WeMakeDevs Night Shift Rules Compliance:
- **6+ Hour Unattended Run**: Continuous background service operation with resilient error handling and memory-safe log tailing.
- **Tirion + Omega Integration**: Coordinates autonomous agent triage (Omega) and execution governance (Tirion).
- **SonarQube Cloud Quality Gate**: Adheres to clean code and strict static analysis standards.
- **Pull-the-Plug Recovery**: Crash/resume safe checkpointing that guarantees zero incident loss or duplication after unexpected termination.

---

## 2. Core Features & User Flow
1. **Fault Generation**: `TargetApi` exposes traditional `[ApiController]` endpoints (`OrdersController`, `UsersController`, `ReportsController`) that trigger intentional exceptions (`DivideByZeroException`, `NullReferenceException`, `FormatException`) either on demand or via `simulate-faults.ps1` (Demo or 6-hour mode).
2. **Exception Sink**: `ExceptionLoggingMiddleware` intercepts all unhandled errors, capturing timestamps, exception messages, and full stack traces, appending them to `logs/app.log`.
3. **Atomic Checkpointing**: `WatcherApi` tails `logs/app.log` via `LogWatcherBackgroundService`. When new incidents arrive, checkpoints are saved atomically to `runs/checkpoint.json` using a temporary file rename strategy.
4. **Agent Triage & Verification**: `CheckRunner` invokes checks (Tirion/Sonar) with exponential backoff and retry.
5. **Morning Report**: Rest APIs (`IncidentsController`, `RunsController`) expose comprehensive incident history, checkpoint state, and resume status.

---

## 3. System Architecture

```mermaid
flowchart TD
    subgraph TargetApi ["Target API (Port 5041)"]
        TC[Controllers: Orders, Users, Reports] -->|Intentional Faults| TS[Services with Bugs]
        TS -->|Unhandled Exception| MW[ExceptionLoggingMiddleware]
        MW -->|Timestamped Log Entry| LOG[(logs/app.log)]
    end

    subgraph WatcherApi ["Watcher API (Port 5051)"]
        LW[LogWatcherBackgroundService] -->|Tails Log| LOG
        LW -->|Detects Incident| CR[CheckRunner with Retry/Backoff]
        CR -->|Saves Atomic Checkpoint| CP[(runs/checkpoint.json)]
        IC[IncidentsController] -->|Queries| LW
        RC[RunsController] -->|Queries/Resumes| CP
    end

    subgraph Test Suites ["Verification"]
        TT[TargetApi.Tests]
        WT[WatcherApi.Tests]
    end
```

---

## 4. Data Flow
1. **HTTP Request**: A client calls an endpoint on `TargetApi` (e.g., `GET /api/reports/parse?date=invalid`).
2. **Exception Capture**: The service throws a `FormatException`. `ExceptionLoggingMiddleware` catches it and appends the timestamp, type, message, and stack trace to `../../logs/app.log`.
3. **Log Tailing**: `WatcherApi`'s `LogWatcherBackgroundService` reads new bytes from `logs/app.log` starting from `LastProcessedLogOffset`.
4. **Checkpoint Update**: Upon processing an incident, `CheckpointService` serializes the updated `CheckpointState` (`LastProcessedLogOffset`, `TotalIncidentsProcessed`, `Status`) to `runs/checkpoint.json.tmp` and atomically renames it to `runs/checkpoint.json`.
5. **API Access**: Operators query `GET /api/runs/checkpoint` and `GET /api/incidents` to review live system status and historical incidents.

---

## 5. Tech Stack & Tradeoffs
- **.NET 8 & C#**: High performance, native `BackgroundService` support, modern dependency injection, and robust JSON serialization.
- **xUnit**: Fast, standard unit testing for services and checkpoint resume logic.
- **PowerShell (`simulate-faults.ps1`)**: Cross-platform automation script for fault simulation in Demo or 6-hour unattended modes.
- **Gemini 3.5 Flash Lite & Tirion / Omega**: Fast, lightweight AI reasoning engine for agentic log triage and root-cause summary generation.
- **Tradeoff**: File-based tailing (`app.log`) and JSON checkpointing (`checkpoint.json`) were chosen over heavy external databases to ensure zero-dependency portability and instant offline testability during night-shift deployments.

---

## 6. MVP Scope & Risks
- **Log Truncation & Checkpoint Reset**: If `app.log` is truncated or rotated, `LogWatcherBackgroundService` safely handles offset resets.
- **Security & Privacy**: No hardcoded secrets, credentials, or proprietary employer code are stored or transmitted.
- **Quality Gate**: The SonarQube quality gate and unit test suite remain clean and fully passing (`dotnet test` passes 100%).
