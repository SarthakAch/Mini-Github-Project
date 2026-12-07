# System Overview — Mini GitHub Classroom (Assignment Workflow System)

**Author:** Bereket (Group 2 — SENG 3000 Software Architecture)  
**Application:** `AssignmentWorkflow` (.NET 10, ASP.NET Core Minimal API, EF Core 10, Blazor Components + Assignment Studio UI)

---

## 1. Purpose & Problem Statement

Mini GitHub Classroom is a lightweight academic assignment management platform modeled around the core workflow of GitHub Classroom, built to demonstrate disciplined software architecture rather than feature bloat. Instructors need a reliable way to publish assignments with due dates, review student submissions, and audit submission history. Students need a single place to discover available assignments, accept them once to provision a linked repository record, submit and resubmit repository URLs with immutable timestamps, and receive confirmation notifications without blocking their request.

## 2. Functional Capabilities

The implemented system satisfies all five professor requirement areas end-to-end:

| Area | Requirement IDs | Implemented Capability | Key Endpoints |
| :--- | :--- | :--- | :--- |
| **User Management** | `USER-01`, `USER-02` | Role-based users (`Instructor`, `Student`) registered behind an administrator key (`X-Registration-Key`) with strict enum and name validation. | `POST /api/users`, `GET /api/users`, `GET /api/users/{userId}` |
| **Assignment Management** | `ASG-01`, `ASG-02`, `ASG-03` | Instructors publish validated assignments (non-blank title/description, non-past UTC due date); students view all available assignments ordered by due date. | `POST /api/assignments`, `GET /api/assignments`, `GET /api/assignments/{assignmentId}` |
| **Assignment Acceptance** | `ACC-01`, `ACC-02`, `ACC-03` | Students accept an assignment to create a `StudentRepository` with a normalized repository slug. Duplicate acceptances are blocked at both the service and database unique-index levels (`409 Conflict`, `ASSIGNMENT_ALREADY_ACCEPTED`). | `POST /api/acceptances`, `GET /api/acceptances/{studentRepositoryId}` |
| **Async Background Processing** | Architectural Constraint | Accepting an assignment publishes an `AssignmentAcceptedEvent` to an in-memory `Channel<T>` queue consumed asynchronously by `AssignmentAcceptedWorker` (`BackgroundService`), persisting a `Notification` record. | `GET /api/notifications/{userId}` |
| **Submission Tracking** | `SUB-01`, `SUB-02`, `SUB-03`, `SUB-04` | Students submit validated `http`/`https` repository URLs. Each submission receives an immutable UTC timestamp, supports multiple resubmissions, tracks the latest submission, and evaluates `"On Time"` vs. `"Late"` against `Assignment.DueDate`. | `POST /api/submissions`, `GET /api/submissions/{submissionId}`, `GET /api/submissions/latest` |
| **Instructor Review & History** | `REV-01`, `REV-02`, `REV-03` | Instructors list all submissions for an assignment (with student names, URLs, timeliness, and review status), mark submissions as `Reviewed`, and inspect chronological history (`Submitted`, `Resubmitted`, `Reviewed`). | `GET /api/assignments/{id}/submissions`, `PATCH /api/submissions/{id}/review`, `GET /api/submissions/{id}/history`, `GET /api/assignments/{id}/history` |

## 3. High-Level System Components

1. **Client Layer:** Reusable Fluent UI Blazor components (`AssignmentWorkflow.Components`) plus the built-in interactive **Assignment Studio** web client (`wwwroot/`) with live role switching (`Admin`, `Instructor`, `Student`), `Demo 403` role-enforcement testing, and a live API Trace drawer.
2. **Web API & Application Layer:** ASP.NET Core Minimal API (`AssignmentWorkflow.Api`) delegating all use cases to framework-free application services (`AssignmentWorkflow.Application`) and domain entities (`AssignmentWorkflow.Domain`).
3. **Background Worker:** `AssignmentAcceptedWorker` (`BackgroundService`) reading `AssignmentAcceptedEvent` items from `InMemoryAssignmentEventQueue` and creating scoped `AssignmentAcceptedEventProcessor` instances to persist notifications asynchronously.
4. **Relational Database:** EF Core 10 (`AssignmentWorkflow.Data`) with 7 versioned migrations (`v1`–`v7`), explicit `IEntityTypeConfiguration<T>` mappings, foreign keys, check constraints, and a composite unique index on `(StudentId, AssignmentId)`. Supports SQL Server as the primary target and SQLite for isolated integration tests and zero-Docker local demos.
-e 

---


# ADR-003: Asynchronous Background Processing for Assignment Acceptance Events

**Author:** Bereket (Group 2 — SENG 3000 Software Architecture)  
**Status:** Accepted  
**Date:** December 6, 2026

---

## Context

When a student accepts an assignment (`POST /api/acceptances`), the system must persist the `StudentRepository` record immediately and also perform post-acceptance side effects—specifically generating and persisting a confirmation `Notification` for the student (and supporting future side effects such as repository provisioning hooks or email alerts).

Running all post-acceptance work synchronously inside the HTTP request handler couples user-facing response latency to downstream notification/provisioning tasks and violates the architectural constraint requiring an asynchronous background workflow.

## Decision

We implemented an **in-process producer/consumer background pipeline** using .NET's `System.Threading.Channels` and ASP.NET Core's `BackgroundService`:

1. **Domain Contract (`AssignmentWorkflow.Domain`):** Defined an immutable `AssignmentAcceptedEvent` record and an `IAssignmentEventQueue` abstraction (`EnqueueAsync` / `DequeueAllAsync`) with zero infrastructure dependencies.
2. **Producer (`AssignmentAcceptanceService`):** After persisting `StudentRepository` to the database, the service enqueues an `AssignmentAcceptedEvent` into `IAssignmentEventQueue` and immediately returns `201 Created` to the student.
3. **Queue (`InMemoryAssignmentEventQueue` in `AssignmentWorkflow.Data`):** Registered as a singleton wrapping an unbounded `Channel<AssignmentAcceptedEvent>` with `SingleReader = true` and `SingleWriter = false`.
4. **Consumer (`AssignmentAcceptedWorker` in `AssignmentWorkflow.Api`):** A `BackgroundService` hosted alongside the API that continuously reads from `DequeueAllAsync(stoppingToken)`. For each event, it creates a fresh DI scope via `IServiceScopeFactory` and invokes `AssignmentAcceptedEventProcessor.ProcessAsync(...)` to persist a `Notification` row via `INotificationRepository`.
5. **Observability (`GET /api/notifications/{userId}`):** Exposes persisted notifications ordered newest first so clients (and the live demo UI) can verify asynchronous completion.

## Rationale

- **Decoupled Latency:** The student receives an immediate `201 Created` response once their `StudentRepository` is saved, without waiting for notification persistence or future repository provisioning steps.
- **Clean Architecture Compliance:** `AssignmentAcceptanceService` depends only on the `IAssignmentEventQueue` domain interface, keeping `System.Threading.Channels` isolated inside `AssignmentWorkflow.Data`.
- **Safe DI Lifetime Management:** Using `IServiceScopeFactory` inside `AssignmentAcceptedWorker` prevents captive-dependency bugs with scoped EF Core `AssignmentDbContext` instances.
- **Zero External Infrastructure Overhead:** Works out of the box in both production and automated `WebApplicationFactory` integration tests (`BackgroundProcessingTests`).

## Alternatives Considered

| Alternative | Why Not Chosen |
| :--- | :--- |
| **Synchronous inline notification write** | Couples HTTP response latency to post-acceptance side effects and does not satisfy the asynchronous background processing architectural requirement. |
| **External message broker (RabbitMQ / Azure Service Bus)** | Adds operational setup and deployment complexity beyond a single-semester project scope; however, our `IAssignmentEventQueue` interface allows swapping in a broker later without changing `Domain` or `Application`. |
| **Task.Run() fire-and-forget inside the endpoint** | Unmanaged background tasks can silently swallow exceptions, lose DI scopes when the HTTP request ends, and fail to shut down gracefully on host stop. |

## Consequences & Trade-offs

- **Positive:** Fast HTTP responses, clean separation of concerns, graceful shutdown via `CancellationToken`, and deterministic testability in `BackgroundProcessingTests`.
- **Drawback / Known Limitation:** Because `InMemoryAssignmentEventQueue` lives in process memory, queued events that have not yet been dequeued would be lost if the API process crashed mid-flight. For a multi-instance production deployment, `InMemoryAssignmentEventQueue` should be replaced with a durable outbox table or external message broker implementing `IAssignmentEventQueue`.
-e 

---

```text
Bereket — How to Push Your Deliverables to Your Branch & Merge to Main
======================================================================

1. Clone or pull the latest repo:
   git clone <Mini-Github-Project-repo-URL>
   cd Mini-Github-Project
   git checkout main
   git pull origin main

2. Create/switch to your branch:
   git checkout -b Bereket

3. Copy the "docs" folder from this package into the root of Mini-Github-Project:
   - Mini-Github-Project/docs/System_Overview.md
   - Mini-Github-Project/docs/ADR-003-Asynchronous-Background-Processing.md

4. Commit and push to your branch:
   git add docs/System_Overview.md docs/ADR-003-Asynchronous-Background-Processing.md
   git commit -m "Add System Overview and ADR-003 (Asynchronous Background Processing)"
   git push -u origin Bereket

5. Open the Mini-Github-Project repository on GitHub, click
   "Compare & pull request" for branch Bereket -> main, and merge it.
```
