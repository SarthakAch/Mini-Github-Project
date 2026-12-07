# Container-Level Architecture Diagram — Mini GitHub Classroom

**Author:** Varsh (Group 2 — SENG 3000 Software Architecture)  
**System:** `AssignmentWorkflow` (4-Layer Clean Architecture)

---

## 1. Container-Level System Architecture

```mermaid
flowchart TB
    subgraph ClientContainer["Client Container (Browser)"]
        UI["Assignment Studio Interactive UI<br/>(wwwroot/index.html, styles.css, app.js)<br/>Role Switcher: Admin | Instructor | Student"]
        Blazor["Fluent UI Blazor Components<br/>(AssignmentWorkflow.Components RCL)"]
    end

    subgraph ApiContainer["Web API Container (ASP.NET Core .NET 10)"]
        Endpoints["Minimal API Endpoints<br/>(UserEndpoints, AssignmentEndpoints,<br/>AcceptanceEndpoints, SubmissionEndpoints,<br/>InstructorReviewEndpoints, NotificationEndpoints)"]
        AppLayer["Application Layer<br/>(UserRegistrationService, AssignmentCreationService,<br/>AssignmentQueryService, AssignmentAcceptanceService,<br/>SubmissionService, InstructorReviewService,<br/>NotificationQueryService)"]
        DomainLayer["Domain Layer (Zero Framework Refs)<br/>(User, Assignment, StudentRepository,<br/>Submission, SubmissionHistoryEntry, Notification,<br/>AssignmentAcceptedEvent, Repository & Queue Interfaces)"]
        DataLayer["Data / Infrastructure Layer<br/>(EF Core 10 AssignmentDbContext,<br/>IEntityTypeConfiguration, Repositories)"]
    end

    subgraph WorkerContainer["Background Worker Container (Hosted Service)"]
        Queue["IAssignmentEventQueue<br/>(InMemoryAssignmentEventQueue / Channel&lt;T&gt;)"]
        Worker["AssignmentAcceptedWorker<br/>(BackgroundService + IServiceScopeFactory)"]
        Processor["AssignmentAcceptedEventProcessor<br/>(Creates Notification Entity)"]
    end

    subgraph DbContainer["Relational Database Container"]
        DB[("SQL Server (Primary / 7 Migrations)<br/>or SQLite (Local Demo & Integration Tests)<br/>Tables: Users, Assignments, StudentRepositories,<br/>Notifications, Submissions, SubmissionHistoryEntries")]
    end

    UI -->|"HTTPS JSON REST API<br/>(X-Registration-Key for Admin)"| Endpoints
    Blazor -->|"IAssignmentApiClient (HTTPS JSON)"| Endpoints

    Endpoints -->|"Calls Use Cases"| AppLayer
    AppLayer -->|"Enforces Domain Rules"| DomainLayer
    AppLayer -->|"Repository Interfaces"| DataLayer
    DataLayer -->|"EF Core 10 SQL"| DB

    AppLayer -->|"Enqueue AssignmentAcceptedEvent"| Queue
    Queue -->|"Async Dequeue Stream"| Worker
    Worker -->|"Scoped DI Execution"| Processor
    Processor -->|"Persist Notification"| DataLayer
```

## 2. Clean Architecture Dependency Rule (4 Layers)

```mermaid
flowchart LR
    Api["AssignmentWorkflow.Api<br/>(Endpoints, Worker, Static UI)"] --> App["AssignmentWorkflow.Application<br/>(Use-Case Services)"]
    Api --> Data["AssignmentWorkflow.Data<br/>(EF Core, Repositories, Channel Queue)"]
    Api --> Contracts["AssignmentWorkflow.Contracts<br/>(Request/Response DTOs)"]
    Components["AssignmentWorkflow.Components<br/>(Fluent UI Blazor Forms & Lists)"] --> Contracts
    App --> Domain["AssignmentWorkflow.Domain<br/>(Entities, Enums, Events, Interfaces)"]
    Data --> Domain
```

- **Domain** has **zero** dependencies on EF Core, ASP.NET Core, or UI packages.
- **Application** references **Domain only**, keeping business rules isolated from HTTP and database details.
- **Data** and **Api** sit on the outer ring, implementing Domain interfaces (`IUserRepository`, `IAssignmentRepository`, `IStudentRepositoryStore`, `ISubmissionRepository`, `ISubmissionHistoryRepository`, `INotificationRepository`, `IAssignmentEventQueue`).
- **Components** references **Contracts only**, communicating strictly over HTTP JSON.

## 3. End-to-End Container Flow by Requirement

| Requirement | Client Action | Web API & Application | Background Worker | Database Effect |
| :--- | :--- | :--- | :--- | :--- |
| `USER-01–02` | Admin registers Instructor/Student | `AdminAccessFilter` validates `X-Registration-Key` → `UserRegistrationService` | — | Inserts row in `Users` (`UserId`, `Name`, `UserRole`) |
| `ASG-01–03` | Instructor publishes / Student lists | `AssignmentCreationService` verifies `UserRole.Instructor` and non-past due date | — | Inserts/queries `Assignments` ordered by `DueDate` |
| `ACC-01–03` | Student accepts assignment | `AssignmentAcceptanceService` verifies `UserRole.Student` & checks duplicate → `409 Conflict` if duplicate | Enqueues `AssignmentAcceptedEvent` → `AssignmentAcceptedWorker` persists `Notification` | Inserts `StudentRepositories` (enforced by unique index on `StudentId, AssignmentId`) & `Notifications` |
| `SUB-01–04` | Student submits / resubmits URL | `SubmissionService` validates `http`/`https` URL, sets immutable UTC timestamp, computes `"On Time"`/`"Late"` | — | Inserts `Submissions` + `"Submitted"` / `"Resubmitted"` row in `SubmissionHistoryEntries` |
| `REV-01–03` | Instructor reviews & audits history | `InstructorReviewService` verifies `UserRole.Instructor`, updates status to `Reviewed` | — | Updates `Submissions.Status` (timestamp immutable) + appends `"Reviewed"` to `SubmissionHistoryEntries` |
-e 

---


# ADR-001: Four-Layer Clean Architecture

**Author:** Varsh (Group 2 — SENG 3000 Software Architecture)  
**Status:** Accepted  
**Date:** December 6, 2026

---

## Context

The Mini GitHub Classroom application must support role-based user management, assignment publishing, duplicate-safe student acceptance, asynchronous background notifications, immutable submission tracking, and instructor review workflows. Because multiple features were built incrementally from separate Scrum Pilot specifications, the architecture needed strict boundaries so new features (such as Submissions and Instructor Review) could be added without breaking existing domain rules or coupling business logic to ASP.NET Core or EF Core.

## Decision

We organized the .NET 10 solution (`UserRoles.slnx`) into a **Four-Layer Clean Architecture** with explicit project-level dependency enforcement:

1. **Domain Layer (`AssignmentWorkflow.Domain`):** Pure C# entities (`User`, `Assignment`, `StudentRepository`, `Submission`, `SubmissionHistoryEntry`, `Notification`), enums (`UserRole`, `SubmissionReviewStatus`, `SubmissionTimeliness`), domain events (`AssignmentAcceptedEvent`), and repository/queue interfaces. Zero NuGet or framework dependencies.
2. **Application Layer (`AssignmentWorkflow.Application`):** Use-case orchestrators (`UserRegistrationService`, `AssignmentCreationService`, `AssignmentQueryService`, `AssignmentAcceptanceService`, `SubmissionService`, `InstructorReviewService`, `AssignmentAcceptedEventProcessor`, `NotificationQueryService`). References `Domain` only.
3. **Infrastructure / Data Layer (`AssignmentWorkflow.Data`):** EF Core 10 `AssignmentDbContext`, entity configurations (`IEntityTypeConfiguration<T>`), SQL Server migrations (`v1`–`v7`), repository implementations, and `InMemoryAssignmentEventQueue`.
4. **Presentation / API Layer (`AssignmentWorkflow.Api`, `AssignmentWorkflow.Contracts`, `AssignmentWorkflow.Components`):** Minimal API endpoints, DI composition root, `AssignmentAcceptedWorker`, immutable DTO contracts, Fluent UI Blazor components, and the interactive Assignment Studio web UI.

## Rationale

- **Compiler-Enforced Boundaries:** Because `Domain` and `Application` are separate `.csproj` assemblies without EF Core or ASP.NET Core references, accidental leakage of HTTP or SQL concerns into business logic fails at compile time.
- **Fast, Isolated Testing:** Domain and Application rules are tested with lightweight in-memory doubles, while full-stack API tests swap SQL Server for an isolated in-memory SQLite relational database via `WebApplicationFactory<Program>`—achieving **96 passing tests in ~2.1 seconds**.
- **Incremental Extensibility:** Adding Submissions (`SUB-01–04`) and Instructor Review (`REV-01–03`) required zero modifications to existing `Assignment` or `StudentRepository` business logic.

## Alternatives Considered

| Alternative | Why Not Chosen |
| :--- | :--- |
| **Simple 2-tier / Minimal API directly calling `DbContext`** | Faster for a tiny prototype, but mixes validation, role enforcement, HTTP status mapping, and persistence together—making role checks and immutability rules harder to unit test and evolve. |
| **Microservices (separate services for Users, Assignments, Submissions)** | Excessive network, deployment, and distributed-transaction overhead for a single-team academic system with tightly related relational entities. |

## Consequences & Trade-offs

- **Positive:** Clear separation of concerns, high testability, easy onboarding across teammates, and direct alignment with the professor's architectural requirements.
- **Drawback:** Requires more files and boilerplate (DTO records in `Contracts`, repository interfaces in `Domain`, and mapping between entities and responses) compared to a single-project API.
-e 

---
