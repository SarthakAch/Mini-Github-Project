# Architecture

The existing domain and database model remain intact. Registration adds an application service, transport contracts and an API host.

| Project | Responsibility | Project dependencies |
|---|---|---|
| Domain | User, UserRole and IUserRepository contract | None |
| Application | Coordinate validation through User and persistence through IUserRepository | Domain only |
| Contracts | CreateUserRequest and UserResponse records | Domain |
| Data | EF context, mapping, migrations and UserRepository | Domain |
| Api | HTTP binding, status codes, administrator access, logging and dependency registration | Application, Contracts, Data |

Flow: request -> endpoint -> registration service -> User constructor -> repository -> database. Success returns only after SaveChangesAsync finishes. The endpoint projects the saved domain user into a response record. GET reads through a fresh scoped context with AsNoTracking.

- Existing domain validation rejects invalid names and undefined roles.
- JSON binding accepts named roles and rejects numeric/unknown role inputs. Missing role is rejected by the application service.
- Domain and Application have no EF, ASP.NET, Blazor or Infrastructure dependency.
- The repository receives a scoped DbContext through constructor injection.
- CancellationToken flows from HTTP request to service to EF.
- A configurable administrator credential restricts both POST and GET. It is not a UserRole value.
- Logs include generated user ID and role, not the name, key or connection string. Unexpected failures produce a generic problem response and server-side logging.
- No browser UI, Aspire host, password storage or full authentication has been added. These remain separate project work.

The integration tests host the actual API and actual EF repository against an isolated SQLite database. They prove request/validation/persistence wiring if they pass, but SQL Server deployment still requires its own verification.

## Story #5 Extension — Instructor Creates Assignments

- **Domain:** Added `Assignment` (`AssignmentId`, `InstructorId`, `Name`, `Description`, `DueDate`, `CreatedAtUtc`) and `IAssignmentRepository`. All business rules (instructor-only creation, non-empty trimmed name/description, max lengths, non-past `DueDate`) live inside `Assignment`.
- **Application:** Added `AssignmentCreationService` coordinating `IUserRepository`, `IAssignmentRepository`, and `TimeProvider` (injectable clock for deterministic tests).
- **Contracts:** Added `CreateAssignmentRequest` and `AssignmentResponse` records (including `ConfirmationMessage`).
- **Data:** Added `AssignmentConfiguration`, `AssignmentRepository`, `DbSet<Assignment>`, frozen `AssignmentsV2Model`, and migration `20261206000200_AddAssignments`.
- **Api:** Added `AssignmentEndpoints` (`POST /api/assignments`, `GET /api/assignments/{assignmentId:guid}`), CORS support, structured logging, and exception-to-HTTP mapping (`400`, `403`, `404`, `201`).
- **Components:** Added `AssignmentWorkflow.Components` RCL containing the Fluent UI `AssignmentCreationForm` and `IAssignmentApiClient`, referencing `Contracts` only.

## Story #6 Extension — Student Views Available Assignments

- **Domain & Data:** Extended `IAssignmentRepository` and `AssignmentRepository` with `ListAllAsync` (`AsNoTracking()`, ordered by `DueDate` then `Name`). No schema changes required.
- **Application:** Added `AssignmentQueryService` (`GetAvailableAsync`) to keep read queries separated from write orchestration (`AssignmentCreationService`) in line with Single Responsibility Principle.
- **Contracts:** Added `AssignmentListItemResponse` record projecting `AssignmentId`, `InstructorId`, `Name`, `Description`, `DueDate`, and `CreatedAtUtc`.
- **Api:** Added `GET /api/assignments` via `AssignmentEndpoints.ListAsync`, returning `200 OK` with `[]` when no assignments exist.
- **Components:** Extended `IAssignmentApiClient`/`AssignmentApiClient` with `GetAssignmentsAsync` and added `AvailableAssignmentsList.razor` with loading, error, empty-state (`"No assignments are currently available."`), and list display states.

## Story #3 Extension — Student Accepts an Assignment

- **Domain:** Added `StudentRepository` (`StudentRepositoryId`, `StudentId`, `AssignmentId`, `RepositoryName`, `AcceptedAtUtc`) and `IStudentRepositoryStore`. Enforces `UserRole.Student` inside the entity constructor and generates a normalized repository slug.
- **Application:** Added `AssignmentAcceptanceService` coordinating `IUserRepository`, `IAssignmentRepository`, `IStudentRepositoryStore`, and `TimeProvider`.
- **Contracts:** Added `AcceptAssignmentRequest` and `AssignmentAcceptanceResponse` (including `ConfirmationMessage`).
- **Data:** Added `StudentRepositoryConfiguration`, `StudentRepositoryStore`, `DbSet<StudentRepository>`, frozen `StudentRepositoriesV3Model`, and migration `20261206000300_AddStudentRepositories`.
- **Api:** Added `AssignmentAcceptanceEndpoints` (`POST /api/acceptances`, `GET /api/acceptances/{studentRepositoryId:guid}`) with structured logging and HTTP 400/403/404/201 mapping.
- **Components:** Extended `IAssignmentApiClient`/`AssignmentApiClient` with `AcceptAssignmentAsync` and added `AssignmentAcceptanceForm.razor` displaying confirmation or error banners.

## Story #4 Extension — Prevent Duplicate Acceptance

- **Domain:** Added `DuplicateAssignmentAcceptanceException` and extended `IStudentRepositoryStore` with `ExistsAsync(studentId, assignmentId)`.
- **Application:** `AssignmentAcceptanceService.AcceptAsync` checks `ExistsAsync` before creating a record and throws `DuplicateAssignmentAcceptanceException` if already accepted.
- **Data:** Enforced defense-in-depth with a unique composite index on `(StudentId, AssignmentId)` (`20261206000400_AddUniqueStudentAssignmentIndex`, `UniqueAcceptanceV4Model`) and concurrency-race translation in `StudentRepositoryStore.AddAsync`.
- **Contracts & Api:** Added `AcceptanceErrorResponse` (`ErrorCode = "ASSIGNMENT_ALREADY_ACCEPTED"`) returned as HTTP `409 Conflict` with warning-level logging.
- **Components:** `AssignmentApiClient` parses `409 Conflict` into `AssignmentAcceptanceResult.ErrorCode`, and `AssignmentAcceptanceForm` displays a clear user-friendly duplicate-acceptance message.

## Story #15 Extension — Background Event Processing Worker

- **Domain:** Added `AssignmentAcceptedEvent` record, `IAssignmentEventQueue` port, `Notification` entity (`NotificationId`, `RecipientUserId`, `AssignmentId`, `Message`, `CreatedAtUtc`), and `INotificationRepository`.
- **Application:** Updated `AssignmentAcceptanceService` to enqueue `AssignmentAcceptedEvent` after persisting `StudentRepository`. Added `AssignmentAcceptedEventProcessor` (creates and persists `Notification`) and `NotificationQueryService`.
- **Data:** Added `InMemoryAssignmentEventQueue` (`System.Threading.Channels`), `NotificationConfiguration`, `NotificationRepository`, `DbSet<Notification>`, frozen `NotificationsV5Model`, and migration `20261206000500_AddNotifications`.
- **Api:** Added `AssignmentAcceptedWorker` (`BackgroundService` consuming the queue via `IServiceScopeFactory` so each event runs in a fresh DI scope) and `NotificationEndpoints` (`GET /api/notifications/{userId:guid}`).

## Stories #8, #9, #23 Extension — Submissions, Timestamps & Timeliness (`SUB-01–04`)

- **Domain:** Added `Submission` (`SubmissionId`, `StudentId`, `AssignmentId`, `RepositoryUrl`, `SubmittedAtUtc`, `IsLate`, `Status`), `SubmissionReviewStatus`, `SubmissionTimeliness`, and `ISubmissionRepository`. Validates absolute `http`/`https` URLs, student-only submission, and compares `SubmittedAtUtc` against `Assignment.DueDate`.
- **Application:** Added `SubmissionService` recording immutable timestamps via `TimeProvider`, supporting multiple resubmissions, and exposing latest submission timeliness status.
- **Contracts:** Added `SubmitAssignmentRequest` and `SubmissionResponse` (with `AssignmentDueDate`, `IsLate`, `TimelinessStatus`, and `Status`).
- **Data:** Added `SubmissionConfiguration` (`CK_Submissions_Status`, `PropertySaveBehavior.Throw` on `SubmittedAtUtc` for immutability), `SubmissionRepository`, `DbSet<Submission>`, frozen `SubmissionsV6Model`, and migration `20261206000600_AddSubmissions`.
- **Api & Components:** Added `SubmissionEndpoints` (`POST /api/submissions`, `GET /api/submissions/{submissionId:guid}`, `GET /api/submissions/latest`) and Fluent UI `AssignmentSubmissionForm` displaying `"On Time"` / `"Late"` feedback.

## Stories #11, #12, #22 Extension — Instructor Review & Submission History (`REV-01–03`)

- **Domain:** Added `SubmissionHistoryEntry` (`SubmissionHistoryEntryId`, `SubmissionId`, `AssignmentId`, `Action`, `OccurredAtUtc`) and `ISubmissionHistoryRepository`; extended `ISubmissionRepository` with `ListByAssignmentAsync` and `UpdateAsync`.
- **Application:** Added `InstructorReviewService` (`ListAssignmentSubmissionsAsync`, `MarkReviewedAsync` verifying `UserRole.Instructor`, `GetSubmissionHistoryAsync`, `GetAssignmentHistoryAsync`); updated `SubmissionService` to append `"Submitted"` / `"Resubmitted"` history entries automatically.
- **Contracts:** Added `AssignmentSubmissionListItemResponse`, `ReviewSubmissionRequest`, and `SubmissionHistoryEntryResponse`.
- **Data:** Added `SubmissionHistoryConfiguration`, `SubmissionHistoryRepository`, `DbSet<SubmissionHistoryEntry>`, frozen `SubmissionHistoryV7Model`, and migration `20261206000700_AddSubmissionHistory`. `SubmissionRepository.UpdateAsync` modifies only `Status`, preserving `SubmittedAtUtc` immutability.
- **Api & Components:** Added `InstructorReviewEndpoints` (`GET /api/assignments/{assignmentId}/submissions`, `PATCH /api/submissions/{submissionId}/review`, `GET /api/submissions/{submissionId}/history`, `GET /api/assignments/{assignmentId}/history`) and Fluent UI `InstructorSubmissionsList` and `SubmissionHistoryLog` components.
