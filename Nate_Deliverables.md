# ADR-002: Relational Database Choice & EF Core Persistence Strategy

**Author:** Nate (Group 2 — SENG 3000 Software Architecture)  
**Status:** Accepted  
**Date:** December 6, 2026

---

## Context

The Mini GitHub Classroom workflow manages strongly related academic entities (`User` → `Assignment` → `StudentRepository` → `Submission` → `SubmissionHistoryEntry` and `Notification`) with strict integrity rules:

- Every assignment must reference a valid `Instructor`.
- A student must **never** be able to accept the same assignment twice, even under concurrent requests (`ACC-03`).
- A submission's `SubmittedAtUtc` timestamp must be **immutable** after creation (`SUB-02`), while `Status` transitions from `Pending` to `Reviewed` (`REV-02`).
- Schema evolution must be auditable and verifiable across feature increments.

## Decision

We selected **Microsoft SQL Server** as our primary relational database accessed through **Entity Framework Core 10** (`AssignmentWorkflow.Data`), paired with **SQLite** for isolated automated integration tests and zero-Docker local presentations:

1. **Explicit Fluent Configurations (`IEntityTypeConfiguration<T>`):** Each entity (`UserConfiguration`, `AssignmentConfiguration`, `StudentRepositoryConfiguration`, `NotificationConfiguration`, `SubmissionConfiguration`, `SubmissionHistoryConfiguration`) defines column lengths, foreign-key delete behaviors (`DeleteBehavior.Restrict`), check constraints (`CK_Users_UserRole`, `CK_Submissions_Status`), and indexes.
2. **Database-Level Duplicate Prevention:** `StudentRepositoryConfiguration` defines a composite unique index on `(StudentId, AssignmentId)`. `StudentRepositoryStore` catches `DbUpdateException` and verifies existence to translate race-condition duplicates cleanly into `DuplicateAssignmentAcceptanceException` → HTTP `409 Conflict` (`ASSIGNMENT_ALREADY_ACCEPTED`).
3. **Database-Enforced Timestamp Immutability:** `SubmissionConfiguration` configures `SubmittedAtUtc` with `Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw)`, preventing accidental timestamp mutation during `InstructorReviewService.MarkReviewedAsync`.
4. **Versioned Migrations (`v1`–`v7`) + Snapshot Verification:** Seven sequential migrations (`InitialUsers` through `AddSubmissionHistory`) are guarded by `DatabaseModelTests.SnapshotMatchesCurrentModel()`, asserting `!context.Database.HasPendingModelChanges()`.
5. **Dual-Provider Flexibility in `Program.cs`:** Production uses `UseSqlServer(connection)`; passing a `.db` / `Data Source=` connection string enables local SQLite relational persistence (`EnsureCreated()`) for zero-infrastructure demos and `WebApplicationFactory` integration tests.

## Rationale

- **ACID & Constraint Enforcement:** Unique composite indexes, foreign keys, and check constraints guarantee data integrity at the database boundary even if two concurrent API requests bypass an application-level check.
- **Native .NET 10 Integration:** EF Core 10 supports `DateOnly` (`Assignment.DueDate`), `DateTimeOffset` (`SubmittedAtUtc`), and strongly typed migrations out of the box.
- **Fast Verification:** Running the full 96-test suite against an in-memory SQLite relational database validates real SQL generation, foreign keys, and unique indexes in ~2.1 seconds without requiring a running SQL Server instance.

## Alternatives Considered

| Alternative | Why Not Chosen |
| :--- | :--- |
| **NoSQL Document Database (MongoDB)** | Lacks native cross-collection foreign-key integrity and relational joins for instructor submission lists (`Submissions` + `Users` + `Assignments`) and chronological audit queries. |
| **Raw ADO.NET / Dapper** | Offers fine-grained SQL control, but requires manually maintaining DDL migration scripts, parameter bindings, and entity mapping boilerplate across 6 tables. |

## Consequences & Trade-offs

- **Positive:** Strong relational integrity, concurrency-safe duplicate prevention, compile-time checked queries, and seamless SQL Server / SQLite portability.
- **Drawback / Implementation Note:** EF Core's SQLite provider cannot translate `ORDER BY` clauses on `DateTimeOffset` columns into SQL. We resolved this cleanly inside the Data layer (`NotificationRepository`, `SubmissionRepository`, `SubmissionHistoryRepository`) by materializing filtered rows and ordering by `DateTimeOffset` in memory, keeping behavior identical across SQL Server and SQLite.
-e 

---


# Quality Attribute Analysis — Mini GitHub Classroom

**Author:** Nate (Group 2 — SENG 3000 Software Architecture)  
**System:** `AssignmentWorkflow` (.NET 10 Clean Architecture)

---

## Primary Scenario: Data Integrity & Concurrency (Preventing Duplicate Assignment Acceptances)

Following the SEI Quality Attribute Scenario structure, our primary architectural quality scenario focuses on **Data Integrity under Concurrent User Actions** (`ACC-03`):

| Scenario Element | Specification |
| :--- | :--- |
| **Source of Stimulus** | A registered `Student` user (e.g., double-clicking **Accept Assignment** or firing parallel requests from two browser tabs). |
| **Stimulus** | Two `POST /api/acceptances` requests arrive for the same `(StudentId, AssignmentId)` pair back-to-back or concurrently. |
| **Artifact** | `AssignmentAcceptanceEndpoints`, `AssignmentAcceptanceService`, `StudentRepositoryStore`, and the `StudentRepositories` database table. |
| **Environment** | Normal system operation with the API connected to the relational database and `AssignmentAcceptedWorker` actively consuming `IAssignmentEventQueue`. |
| **Response** | The first request persists exactly one `StudentRepository` record, enqueues one `AssignmentAcceptedEvent`, and returns `201 Created`. The second request is rejected cleanly with `409 Conflict` and machine-readable `AcceptanceErrorResponse` (`errorCode: "ASSIGNMENT_ALREADY_ACCEPTED"`), creating no second repository record and enqueuing no duplicate background notification. |
| **Response Measure** | **Actual Measured Result (Verified):** In `AssignmentAcceptanceApiTests` and `AssignmentAcceptanceServiceTests` (part of the 96/96 passing suite), 100% of duplicate acceptance attempts return HTTP `409 Conflict` with `ASSIGNMENT_ALREADY_ACCEPTED`, leaving `Count(StudentRepositories) == 1` and `Count(Notifications) == 1`. **Target Production SLO (Untested at scale):** 0 duplicate rows across 100 concurrent requests per second. |

### Architectural Tactics Used to Satisfy This Scenario

1. **Defense in Depth (Service + Database):** `AssignmentAcceptanceService` performs an application-level `ExistsAsync(studentId, assignmentId)` check before inserting, and `StudentRepositoryConfiguration` enforces a **database-level unique composite index** (`IX_StudentRepositories_StudentId_AssignmentId`) so concurrent race conditions still fail deterministically.
2. **Exception Translation:** `StudentRepositoryStore.AddAsync` catches `DbUpdateException`, checks `ExistsAsync`, and throws `DuplicateAssignmentAcceptanceException`, which `AssignmentAcceptanceEndpoints` maps to HTTP `409 Conflict` instead of an unhandled `500 Internal Server Error`.
3. **Event Atomicity Guard:** `IAssignmentEventQueue.EnqueueAsync` is invoked *only after* `StudentRepositoryStore.AddAsync` succeeds, guaranteeing failed or duplicate acceptances never trigger phantom background notifications.

---

## Supporting Scenario: Responsiveness via Asynchronous Decoupling

| Scenario Element | Specification |
| :--- | :--- |
| **Source of Stimulus** | A registered `Student` user accepting an assignment. |
| **Stimulus** | `POST /api/acceptances` triggers repository creation and post-acceptance notification persistence. |
| **Artifact** | `AssignmentAcceptanceService`, `InMemoryAssignmentEventQueue` (`Channel<T>`), and `AssignmentAcceptedWorker` (`BackgroundService`). |
| **Environment** | Normal operation under load. |
| **Response** | The API persists `StudentRepository`, enqueues `AssignmentAcceptedEvent` to `Channel<T>`, and immediately returns `201 Created`. `AssignmentAcceptedWorker` processes the event asynchronously on a background thread and persists the `Notification` row. |
| **Response Measure** | **Actual Measured Result (Verified):** In live Assignment Studio testing (via the API Trace drawer) and `BackgroundProcessingTests`, `POST /api/acceptances` completes in single-digit milliseconds locally and `GET /api/notifications/{userId}` returns the persisted notification within `< 1 second`. **Target Production SLO (Untested at scale):** 95th-percentile acceptance HTTP response `< 150 ms` independent of downstream notification/provisioning latency. |
-e 

---


# Verification & Actual Test Results — Mini GitHub Classroom

**Author:** Nate (Group 2 — SENG 3000 Software Architecture)  
**Date Verified:** December 6, 2026

---

## 1. Automated Test Suite Results (Actual)

Executed from `UserRoles/`:

```sh
dotnet test UserRoles.slnx
```

- **Total Tests:** `96`
- **Passed:** `96`
- **Failed:** `0`
- **Skipped:** `0`
- **Duration:** `2.1 seconds` (isolated in-memory SQLite relational test host via `WebApplicationFactory<Program>` + unit tests + EF Core model snapshot verification)

## 2. Requirement-to-Verification Traceability Matrix

| Requirement | Description | Automated Test Coverage | Live UI Verification (`Assignment Studio`) |
| :--- | :--- | :--- | :--- |
| `USER-01`, `USER-02` | User roles (`Instructor`, `Student`), registration, `X-Registration-Key` auth | `UserTests`, `RegistrationServiceTests`, `RegistrationApiTests` | Registered `Brian Dietrick (Instructor)` & `Sarthak Acharya (Student)` via Admin tab (`201 Created`, `GET /api/users` `200 OK`) |
| `ASG-01`, `ASG-02` | Instructor creates assignment; domain validation & role enforcement | `AssignmentTests`, `AssignmentCreationServiceTests`, `AssignmentApiTests` | Published assignment as Instructor (`201 Created`); tested **Demo 403** as Student (`403 Forbidden`) |
| `ASG-03` | Student views available assignments ordered by due date + empty state | `AssignmentQueryServiceTests`, `AssignmentApiTests` | Verified empty state before creation and ordered assignment cards after publishing |
| `ACC-01`, `ACC-02` | Student accepts assignment; linked `StudentRepository` with slug | `StudentRepositoryTests`, `AssignmentAcceptanceServiceTests`, `AssignmentAcceptanceApiTests` | Clicked **Accept Assignment** as Student (`201 Created` + normalized repo name) |
| `ACC-03` | Prevent duplicate acceptance (service + DB unique index) | `AssignmentAcceptanceServiceTests`, `AssignmentAcceptanceApiTests`, `DatabaseModelTests` | Clicked **Accept Assignment** a second time → `409 Conflict` (`ASSIGNMENT_ALREADY_ACCEPTED`) |
| Async Constraint | `Channel<T>` queue + `AssignmentAcceptedWorker` (`BackgroundService`) | `BackgroundProcessingTests` | Observed persisted notification auto-appear in **Background Worker Notifications** panel |
| `SUB-01–04` | Validated repo URL, immutable UTC timestamp, multiple resubmissions, `"On Time"`/`"Late"` | `SubmissionTests`, `SubmissionServiceTests`, `SubmissionApiTests` | Submitted and resubmitted repo URLs; verified **Latest Recorded Submission** card with UTC timestamp and `"On Time"` badge |
| `REV-01–03` | Instructor views submissions, marks `Reviewed`, views chronological history | `InstructorReviewTests` | Inspected assignment submissions, clicked **Mark Reviewed** (`200 OK`), verified `Submitted` → `Resubmitted` → `Reviewed` timeline |
| EF Core Schema | All 7 migrations match `AssignmentDbContext` model snapshot | `DatabaseModelTests.SnapshotMatchesCurrentModel()` | Passed (`!HasPendingModelChanges()`) |

## 3. Notes on Test vs. Production Environment

- All **96/96** automated tests and live UI checks above represent **actual observed results** on December 6, 2026.
- High-concurrency production throughput figures in `Quality_Attribute_Analysis.md` are explicitly labeled as **targets** rather than measured load-test results.
-e 

---

```text
Nate — How to Push Your Deliverables to Your Branch & Merge to Main
===================================================================

