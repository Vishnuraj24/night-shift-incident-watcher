# Plan: Overnight Incident Watcher (WeMakeDevs Night Shift)

## 1. Omega Agent Handoff (`IAgentRunner` & `OmegaAgentRunner`)
- **File**: `WatcherApi/Services/AgentRunner.cs`
- **Interface**:
  ```csharp
  public interface IAgentRunner
  {
      Task<string> AnalyzeIncidentAsync(string exceptionType, string message, string stackTrace, CancellationToken cancellationToken = default);
  }
  ```
- **Implementation (`OmegaAgentRunner`)**:
  - Connects to Gemini 3.5 Flash Lite API (or local/mock fallback if rate-limited or offline).
  - Implements robust rate-limit (HTTP 429) and timeout fallback (returning structured markdown triage report) so a single API failure or rate limit never crashes the 6-hour unattended run.

## 2. Safe Log Tailing & Dedup (`LogWatcherBackgroundService`)
- **File**: `WatcherApi/Services/LogWatcherBackgroundService.cs`
- **Behavior**:
  - Tails `../../logs/app.log` incrementally using offset tracking.
  - Detects `FormatException` (and other exception types).
  - Deduplicates repeated faults using a rolling cooldown/hash mechanism to prevent log/report spam.
  - Automatically invokes `IAgentRunner` for triage on un-deduplicated `FormatException` entries, saving review-ready incident reports under `runs/incident-report-{guid}.md`.

## 3. SonarQube & Tirion Verification (`CheckRunner`)
- **File**: `WatcherApi/Services/CheckRunner.cs`
- **Integration**:
  - Connects `CheckRunner` to Tirion/SonarQube Cloud quality gate validation.
  - Maintains exponential backoff and retry logic (3 retries).
  - Keeps SonarQube Cloud quality gate passing on `main` without committing any secrets or employer code.

## 4. Automated Tests (`WatcherApi.Tests`)
- **Files**: `WatcherApi.Tests/AgentRunnerTests.cs`, `WatcherApi.Tests/LogWatcherTests.cs`
- **Tests to Add**:
  - Test `OmegaAgentRunner` graceful handling of timeout/rate-limit fallback.
  - Test `LogWatcherBackgroundService` deduplication and report generation under `runs/`.
  - Test checkpoint persistence and crash/resume integrity.

## 5. Clean Reset & 6-Hour Run Checklist
- **Reset**:
  - Clear `logs/app.log` and `runs/checkpoint.json` (or reset offset to 0).
- **6-Hour Unattended Run**:
  - Start `TargetApi` and `WatcherApi`.
  - Run `simulate-faults.ps1` in 6-hour mode (or demo mode).
- **Demo Video Verification**:
  - Verify pull-the-plug recovery (kill `WatcherApi` mid-run, trigger fault, restart, verify offset advances without duplication).
