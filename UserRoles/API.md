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

## GET /api/users/{userId}

Added to make the POST Location URL usable and to verify saved data. Returns 200 with the same response shape, 404 if the user is absent, or 401 for a missing/incorrect credential. The route requires a GUID identifier.

## Manual checks

Use Registration.http as the shareable template. Store your actual key only in the ignored Registration.local.http copy. Request 01 must finish before request 02 can use its returned ID. See README for database and launch steps.

A normal browser visit to `/` returns 404 because this update has no homepage. A student/instructor login and a registration UI are not implemented by these four backend tasks.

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
