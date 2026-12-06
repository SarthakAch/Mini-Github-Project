# Mini GitHub Classroom — Assignment Workflow Foundation

Clean Architecture (.NET 10, ASP.NET Core Minimal API, EF Core 10, Fluent UI Blazor Components, SQL Server + in-memory SQLite test host) implementing **Specs #1–#7**:

1. **User Roles (`USER-01`):** `UserRole` (`Instructor`, `Student`) and `User` domain entity.
2. **User Registration (`USER-02`):** `POST /api/users` and `GET /api/users/{userId}` with role validation and `X-Registration-Key` admin access filter.
3. **Instructor Creates Assignments (`ASG-01`, `ASG-02`):** `POST /api/assignments`, `GET /api/assignments/{assignmentId}`, domain validation (non-empty name/description, non-past due date, Instructor-only), and Fluent UI `AssignmentCreationForm`.
4. **Student Views Available Assignments (`ASG-03`):** `GET /api/assignments` (ordered by due date) and Fluent UI `AvailableAssignmentsList` with empty-state handling.
5. **Student Accepts an Assignment (`ACC-01`, `ACC-02`):** `POST /api/acceptances`, `GET /api/acceptances/{studentRepositoryId}`, `StudentRepository` persistence, and Fluent UI `AssignmentAcceptanceForm`.
6. **Prevent Duplicate Acceptance (`ACC-03`):** Service check + unique composite DB index on `(StudentId, AssignmentId)` returning HTTP `409 Conflict` with `ASSIGNMENT_ALREADY_ACCEPTED`.
7. **Background Event Processing Worker (Async Requirement):** `AssignmentAcceptedEvent` enqueued to `IAssignmentEventQueue` (`System.Threading.Channels`), consumed asynchronously by `AssignmentAcceptedWorker` (`BackgroundService`), persisting `Notification` records readable via `GET /api/notifications/{userId}`.

## Solution Structure

- `src/AssignmentWorkflow.Domain` — Entities, domain events, repository/queue contracts (zero framework dependencies)
- `src/AssignmentWorkflow.Application` — Use-case services and event processor (references `Domain` only)
- `src/AssignmentWorkflow.Contracts` — Immutable request/response DTO records
- `src/AssignmentWorkflow.Data` — EF Core `AssignmentDbContext`, entity configurations, repositories, migrations (v1–v5), and `InMemoryAssignmentEventQueue`
- `src/AssignmentWorkflow.Api` — Minimal API endpoints, DI wiring, CORS, logging, and `AssignmentAcceptedWorker` (`BackgroundService`)
- `src/AssignmentWorkflow.Components` — Reusable Fluent UI Blazor components (`AssignmentCreationForm`, `AvailableAssignmentsList`, `AssignmentAcceptanceForm`) referencing `Contracts` only
- `tests/AssignmentWorkflow.Tests` — Unit, EF model/snapshot, and end-to-end API + background worker integration tests

## 1. Build and Run Tests (No SQL Server Required)

Install the .NET 10 SDK and run from `UserRoles/`:

```sh
dotnet restore UserRoles.slnx
dotnet build UserRoles.slnx
dotnet test UserRoles.slnx
```

Integration tests run against an isolated in-memory SQLite relational database via `WebApplicationFactory<Program>`, verifying HTTP routes, validation, persistence, unique constraints, and the hosted background worker without requiring a local SQL Server instance.

## 2. Apply Migrations to SQL Server (Production / Live Demo)

Set your SQL Server connection string and apply migrations v1 through v5:

```sh
export ASSIGNMENT_DB_CONNECTION='Server=localhost,1433;Database=AssignmentWorkflow;User Id=YOUR_SQL_LOGIN;Password=YOUR_PASSWORD;Encrypt=True;TrustServerCertificate=True'
dotnet tool restore
dotnet ef database update --project src/AssignmentWorkflow.Data
dotnet ef migrations has-pending-model-changes --project src/AssignmentWorkflow.Data
```

## 3. Start the Web API

In the same terminal with `ASSIGNMENT_DB_CONNECTION` set:

```sh
export RegistrationAdmin__Key="$(openssl rand -hex 32)"
dotnet dev-certs https --trust
dotnet run --project src/AssignmentWorkflow.Api --launch-profile https
```

The API listens on `https://localhost:7043` and starts `AssignmentAcceptedWorker` automatically.

## 4. Manual API Verification (VS Code REST Client)

Use the included `.http` files (copy to `*.local.http` before pasting your local `RegistrationAdmin__Key`):
- `Registration.http` — User creation and role validation (`POST/GET /api/users`)
- `Assignments.http` — Assignment creation, validation, and listing (`POST/GET /api/assignments`)
- `Acceptances.http` — Assignment acceptance, duplicate `409 Conflict` check, and async notification verification (`POST/GET /api/acceptances`, `GET /api/notifications/{userId}`)

## 5. Handoff Notes for Next Features (Submissions & Instructor Review)

- Extend `AssignmentDbContext` with `Submission` (`SubmissionId`, `AssignmentId`, `StudentId`, `RepositoryUrl`, `SubmittedAtUtc`, `Status`) and its `IEntityTypeConfiguration<Submission>`.
- **Migration convention:** Keep `UserRolesV1Model`, `AssignmentsV2Model`, `StudentRepositoriesV3Model`, `UniqueAcceptanceV4Model`, and `NotificationsV5Model` frozen. Add a new frozen `V6` model class, create the next migration calling it in `BuildTargetModel`, and update `AssignmentDbContextModelSnapshot` so `DatabaseModelTests.SnapshotMatchesCurrentModel()` continues to pass.
- See `Architecture.md`, `API.md`, and `Database.md` for full layer rules, endpoint contracts, and schema details.
