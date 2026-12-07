# Mini GitHub Classroom — Assignment Workflow System

Complete Clean Architecture implementation (.NET 10, ASP.NET Core Minimal API, EF Core 10, Fluent UI Blazor Components, SQL Server + in-memory SQLite test host) covering **all professor functional and architectural requirements**:

1. **User Management (`USER-01–02`):** `UserRole` (`Instructor`, `Student`) and registration (`POST/GET /api/users` behind `X-Registration-Key`).
2. **Assignment Management (`ASG-01–03`):** Instructor creates assignments (`POST/GET /api/assignments`) with domain validation; Students view all available assignments ordered by due date (`GET /api/assignments`, `AssignmentCreationForm`, `AvailableAssignmentsList`).
3. **Assignment Acceptance & Duplicate Prevention (`ACC-01–03`):** Students accept assignments (`POST/GET /api/acceptances`, `AssignmentAcceptanceForm`), creating `StudentRepository` records; duplicate acceptances are blocked at both service and DB unique-index levels (`409 Conflict`, `ASSIGNMENT_ALREADY_ACCEPTED`).
4. **Asynchronous Background Processing (Required Architectural Constraint):** `AssignmentAcceptedEvent` enqueued to `IAssignmentEventQueue` (`System.Threading.Channels`), consumed by `AssignmentAcceptedWorker` (`BackgroundService`), persisting `Notification` records readable via `GET /api/notifications/{userId}`.
5. **Submission Tracking (`SUB-01–04`):** Students submit validated `http`/`https` repository URLs (`POST/GET /api/submissions`, `AssignmentSubmissionForm`) with immutable UTC timestamps (`PropertySaveBehavior.Throw`), multiple resubmissions, latest-timestamp tracking (`GET /api/submissions/latest`), and `"On Time"` / `"Late"` evaluation against `Assignment.DueDate`.
6. **Instructor Review & History (`REV-01–03`):** Instructors view all submissions with student names and statuses (`GET /api/assignments/{assignmentId}/submissions`, `InstructorSubmissionsList`), mark submissions as `Reviewed` (`PATCH /api/submissions/{submissionId}/review`), and inspect chronological submission/assignment history logs (`GET /api/submissions/{submissionId}/history`, `GET /api/assignments/{assignmentId}/history`, `SubmissionHistoryLog`).

## Solution Structure (4-Layer Clean Architecture)

- `src/AssignmentWorkflow.Domain` — Entities, enums, domain events, repository/queue interfaces (zero framework dependencies)
- `src/AssignmentWorkflow.Application` — Use-case services and background event processor (references `Domain` only)
- `src/AssignmentWorkflow.Contracts` — Immutable request/response DTO records
- `src/AssignmentWorkflow.Data` — EF Core `AssignmentDbContext`, `IEntityTypeConfiguration<T>` mappings, repositories, migrations (`v1`–`v7`), and `InMemoryAssignmentEventQueue`
- `src/AssignmentWorkflow.Api` — ASP.NET Core Minimal API endpoints, DI wiring, CORS, structured logging, and `AssignmentAcceptedWorker` (`BackgroundService`)
- `src/AssignmentWorkflow.Components` — Reusable Fluent UI Blazor components (`AssignmentCreationForm`, `AvailableAssignmentsList`, `AssignmentAcceptanceForm`, `AssignmentSubmissionForm`, `InstructorSubmissionsList`, `SubmissionHistoryLog`) referencing `Contracts` only
- `tests/AssignmentWorkflow.Tests` — Unit, EF model/snapshot, and end-to-end API + background worker integration tests

## 1. Build and Run Tests (No SQL Server Required)

Install the .NET 10 SDK and run from `UserRoles/`:

```sh
dotnet restore UserRoles.slnx
dotnet build UserRoles.slnx
dotnet test UserRoles.slnx
```

Integration tests run against an isolated in-memory SQLite relational database via `WebApplicationFactory<Program>`, verifying all endpoints, role checks, validation, unique constraints, timestamp immutability, review status updates, chronological history, and the live `BackgroundService` worker without needing SQL Server installed.

## 2. Apply Migrations to SQL Server (Production / Live Demo)

```sh
export ASSIGNMENT_DB_CONNECTION='Server=localhost,1433;Database=AssignmentWorkflow;User Id=YOUR_SQL_LOGIN;Password=YOUR_PASSWORD;Encrypt=True;TrustServerCertificate=True'
dotnet tool restore
dotnet ef database update --project src/AssignmentWorkflow.Data
dotnet ef migrations has-pending-model-changes --project src/AssignmentWorkflow.Data
```

## 3. Start the Web API

```sh
export RegistrationAdmin__Key="$(openssl rand -hex 32)"
dotnet dev-certs https --trust
dotnet run --project src/AssignmentWorkflow.Api --launch-profile https
```

The API listens on `https://localhost:7043` and starts `AssignmentAcceptedWorker` automatically.

## 4. Interactive Presentation UI

Open **`https://localhost:7043/`** in your browser once the API is running to launch **Assignment Studio** (`src/AssignmentWorkflow.Api/wwwroot/`):

- **Role Switcher (`Admin` | `Instructor` | `Student`):** Switch workspaces and active personas at any time, or enable **Demo 403** to pick a mismatched role and demonstrate backend `403 Forbidden` enforcement live.
- **Admin:** Connect with your session `X-Registration-Key`, register Instructors/Students (`POST /api/users`), and list registered users (`GET /api/users`).
- **Instructor:** Create assignments, inspect student submissions, click **Mark Reviewed**, and view chronological submission/assignment history logs.
- **Student:** View available assignments, click **Accept Assignment** (click twice to demo `409 Conflict` duplicate prevention), watch **Background Worker Notifications** arrive from `AssignmentAcceptedWorker`, and submit/resubmit repository URLs with live `"On Time"`/`"Late"` status.
- **Live API Trace Drawer:** Click **API Trace** in the top bar to show every live HTTP call, status code, and JSON payload during your presentation.

## 5. Manual End-to-End Verification (VS Code REST Client)

Copy each `.http` file to `*.local.http` before adding your local `RegistrationAdmin__Key`:
- `Registration.http` — User registration & role validation (`USER-01–02`)
- `Assignments.http` — Assignment creation & student listing (`ASG-01–03`)
- `Acceptances.http` — Acceptance, `409 Conflict` duplicate prevention, & async notification (`ACC-01–03` + Background Worker)
- `Submissions.http` — Repository URL submission, resubmission, & `"On Time"`/`"Late"` check (`SUB-01–04`)
- `Reviews.http` — Instructor submission list, mark as `Reviewed`, & chronological history logs (`REV-01–03`)

See `Architecture.md`, `API.md`, and `Database.md` for full design details and schema documentation.
