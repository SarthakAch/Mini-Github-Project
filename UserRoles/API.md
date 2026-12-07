# User registration API

Base address for the supplied launch profile: https://localhost:7043.

Both routes require `X-Registration-Key` equal to the server's `RegistrationAdmin__Key` environment variable. This temporary administrator credential is separate from the two user roles. Use HTTPS. Do not store the key in a Blazor client or distribute it to student users.

## POST /api/users

Content-Type: application/json

```json
{
  "name": "Sarthak Acharya",
  "userRole": "Student"
}
```

Required inputs:
- name: nonblank string; trimmed; at most 100 characters after trimming.
- userRole: Instructor or Student. Named enum matching is case-insensitive. Numeric values, numeric strings, unsupported names, missing and null roles are rejected.

201 Created returns a confirmation with userId, trimmed name and canonical userRole (Instructor or Student). The Location header points to `/api/users/{userId}`. User creation is persisted before the response. Display names are not unique identifiers; repeated valid POST requests create separate users with different IDs.

Status outcomes:
- 201: user persisted.
- 400: missing/invalid values or malformed JSON. Domain validation uses a validation-problem response; JSON-binding failures can have an empty body.
- 401: a valid request is missing the correct administrator credential.
- 415: unsupported request media type.
- 500: unexpected server/database failure; no successful confirmation is sent.

## GET /api/users

Returns `200 OK` with a JSON array of all registered `UserResponse` records ordered by name (requires `X-Registration-Key`). Used by the interactive presentation UI to populate the persona switcher.

## GET /api/users/{userId}

Added to make the POST Location URL usable and to verify saved data. Returns 200 with the same response shape, 404 if the user is absent, or 401 for a missing/incorrect credential. The route requires a GUID identifier.

## Manual checks

Use Registration.http as the shareable template. Store your actual key only in the ignored Registration.local.http copy. Request 01 must finish before request 02 can use its returned ID. See README for database and launch steps.

Visiting `/` in a browser serves the interactive presentation UI (`wwwroot/index.html`) for demonstrating all Admin, Instructor, and Student workflows live.

## POST /api/assignments

Creates a new assignment for an existing Instructor.

```json
{
  "instructorId": "00000000-0000-0000-0000-000000000000",
  "name": "Clean Architecture Lab",
  "description": "Implement assignment creation with unit and integration tests.",
  "dueDate": "2026-12-20"
}
```

Required inputs:
- `instructorId`: GUID of an existing user with `UserRole.Instructor`.
- `name`: non-blank string; trimmed; at most 200 characters.
- `description`: non-blank string; trimmed; at most 2000 characters.
- `dueDate`: valid calendar date (`YYYY-MM-DD`), today (UTC) or in the future.

Status outcomes:
- `201 Created`: assignment persisted; returns `AssignmentResponse` (including `confirmationMessage`) and `Location: /api/assignments/{assignmentId}`.
- `400 Bad Request`: missing/invalid fields or past due date (`ValidationProblemDetails`).
- `403 Forbidden`: `instructorId` belongs to a `Student` user.
- `404 Not Found`: `instructorId` does not exist.

## GET /api/assignments/{assignmentId}

Returns `200 OK` with `AssignmentResponse`, or `404 Not Found` if absent. See `Assignments.http` for REST Client examples.

## GET /api/assignments

Returns `200 OK` with a JSON array of `AssignmentListItemResponse` objects (`assignmentId`, `instructorId`, `name`, `description`, `dueDate`, `createdAtUtc`) ordered by `dueDate` ascending then `name`. Returns `[]` when no assignments are available.

## POST /api/acceptances

Accepts an assignment on behalf of an existing Student and creates a linked repository record.

```json
{
  "studentId": "00000000-0000-0000-0000-000000000000",
  "assignmentId": "00000000-0000-0000-0000-000000000000"
}
```

Status outcomes:
- `201 Created`: repository record persisted; returns `AssignmentAcceptanceResponse` (including `repositoryName` and `confirmationMessage`) and `Location: /api/acceptances/{studentRepositoryId}`.
- `400 Bad Request`: empty `studentId` or `assignmentId` (`ValidationProblemDetails`).
- `403 Forbidden`: `studentId` belongs to an `Instructor` user.
- `404 Not Found`: `studentId` or `assignmentId` does not exist.
- `409 Conflict`: student has already accepted this assignment; returns machine-readable `AcceptanceErrorResponse`:

```json
{
  "errorCode": "ASSIGNMENT_ALREADY_ACCEPTED",
  "message": "This assignment has already been accepted by the student.",
  "studentId": "00000000-0000-0000-0000-000000000000",
  "assignmentId": "00000000-0000-0000-0000-000000000000"
}
```

## GET /api/acceptances/{studentRepositoryId}

Returns `200 OK` with `AssignmentAcceptanceResponse`, or `404 Not Found` if absent. See `Acceptances.http` for REST Client examples.

## GET /api/notifications/{userId}

Returns `200 OK` with a JSON array of `NotificationResponse` records (`notificationId`, `recipientUserId`, `assignmentId`, `message`, `createdAtUtc`) generated asynchronously by `AssignmentAcceptedWorker`, ordered newest first. Returns `[]` if no notifications exist yet.

## POST /api/submissions

Records a student's repository URL submission with an immutable UTC timestamp and due-date timeliness evaluation. Multiple submissions are allowed; each is stored as an immutable record.

```json
{
  "studentId": "00000000-0000-0000-0000-000000000000",
  "assignmentId": "00000000-0000-0000-0000-000000000000",
  "repositoryUrl": "https://github.com/SarthakAch/Mini-Github-Project"
}
```

Status outcomes:
- `201 Created`: submission persisted; returns `SubmissionResponse` (including `submittedAtUtc`, `assignmentDueDate`, `isLate`, `timelinessStatus` (`"On Time"` or `"Late"`), and `status`) and `Location: /api/submissions/{submissionId}`.
- `400 Bad Request`: invalid URL or empty identifiers (`ValidationProblemDetails`).
- `403 Forbidden`: `studentId` belongs to an `Instructor`.
- `404 Not Found`: `studentId` or `assignmentId` does not exist.

## GET /api/submissions/{submissionId}

Returns `200 OK` with `SubmissionResponse`, or `404 Not Found` if absent.

## GET /api/submissions/latest?studentId={guid}&assignmentId={guid}

Returns `200 OK` with the most recent `SubmissionResponse` (including latest timestamp and `"On Time"`/`"Late"` status) for the student and assignment, or `404 Not Found` if no submissions exist.

## GET /api/assignments/{assignmentId}/submissions

Returns `200 OK` with a JSON array of `AssignmentSubmissionListItemResponse` entries (`submissionId`, `studentId`, `studentName`, `assignmentId`, `repositoryUrl`, `submittedAtUtc`, `assignmentDueDate`, `isLate`, `timelinessStatus`, `status`) ordered newest first, or `404 Not Found` if the assignment does not exist.

## PATCH /api/submissions/{submissionId}/review

Marks a submission as `Reviewed` on behalf of a verified instructor and appends a `"Reviewed"` entry to the submission history log.

```json
{
  "instructorId": "00000000-0000-0000-0000-000000000000",
  "status": "Reviewed"
}
```

Status outcomes:
- `200 OK`: updated `SubmissionResponse` with `status: "Reviewed"` (and unchanged `submittedAtUtc`).
- `400 Bad Request`: empty identifiers or unsupported status.
- `403 Forbidden`: `instructorId` belongs to a `Student`.
- `404 Not Found`: instructor or submission does not exist.

## GET /api/submissions/{submissionId}/history

Returns `200 OK` with a chronological array of `SubmissionHistoryEntryResponse` (`action`: `"Submitted"`, `"Resubmitted"`, `"Reviewed"` + `occurredAtUtc`) for that submission, or `404 Not Found`.

## GET /api/assignments/{assignmentId}/history

Returns `200 OK` with the chronological array of all `SubmissionHistoryEntryResponse` events across the assignment, or `404 Not Found`. See `Reviews.http` for REST Client examples.
