# Architecture and AI-Assisted Development

This document explains the architecture that is present in the repository. It also describes the tests and the use of AI during development.

## Backend Architecture

### Projects and Responsibilities

The backend is split into four projects:

| Project | Responsibility |
|---|---|
| `Assignments.Core` | Entities, DTOs, repository and service interfaces, services, and business exceptions |
| `Assignments.Infrastructure` | EF Core `DbContext`, entity configuration, migrations, and SQLite repositories |
| `Assignments.Api` | HTTP controllers, dependency injection, configuration, Swagger, exception handling, seed data, and the archive worker |
| `Assignments.UnitTests` | Unit tests for entities and Core services, plus focused SQLite persistence tests |

The dependency direction is:

- `Assignments.Core` has no dependency on EF Core, ASP.NET Core, or Infrastructure.
- `Assignments.Infrastructure` depends on Core.
- `Assignments.Api` depends on Core and Infrastructure.
- `Assignments.UnitTests` depends on Core and Infrastructure.
- The Angular frontend is a separate client and communicates with the API over HTTP.

### Entities and Business Rules

`Assignment` keeps the main state rules inside the entity. Its setters are private, and state changes use named methods. These methods cover completion, reopening, detail updates, manual archiving, restore, and automatic archive eligibility.

Important rules include:

- Completing an assignment sets `EndDate` in UTC.
- An assignment cannot be completed before its start date. Completion on the start date is allowed.
- Completing it again does not replace the original end date.
- Reopening clears `EndDate` and clears automatic archive suppression.
- Manual archive does not change completion state or end date.
- Restoring a completed assignment sets `AutoArchiveSuppressed` to `true`.
- An assignment is eligible for automatic archive only after more than seven full days.
- A repeated operation that changes no state does not change `UpdatedAt`.
- A completed assignment cannot move its start date after the existing completion date.

`TaskType` has a one-to-many relationship with assignments. The fixed task types are Personal, Work, and Study.

### DTOs, Repositories, Services, and Controllers

Request DTOs define the public input fields and use Data Annotations. Response DTOs prevent entities and internal fields from being exposed directly.

Repositories handle data access:

- Read queries use `AsNoTracking` where tracking is not needed.
- Response data is projected in the database, including the task type name.
- Filtering and sorting run in SQLite.
- The default list excludes archived assignments.
- Automatic archive uses `ExecuteUpdateAsync` and does not load eligible rows into memory.

Services coordinate repository calls and entity methods. They validate that task types exist, use `TimeProvider`, save only when a state change is needed, and return DTOs.

Controllers are thin. They bind HTTP input, pass cancellation tokens to services, return the correct status codes, and leave business rules to Core.

### Dependency Injection

The API registers:

- `AssignmentsDbContext` with SQLite.
- Repositories and application services as scoped services.
- `TimeProvider.System` as a singleton.
- `AssignmentArchiveWorker` as a hosted service.
- `GlobalExceptionHandler` through the built-in exception handler support.

The background worker creates a new service scope for every archive run. It does not inject scoped services into the singleton worker.

### HTTP Request Flow

```mermaid
flowchart LR
    U[Hebrew Angular UI] -->|HTTP JSON| C[API Controllers]
    C --> S[Core Services]
    S --> E[Assignment Entity Rules]
    S --> RI[Repository Interfaces]
    R[Infrastructure Repositories] -. implement .-> RI
    R --> D[EF Core DbContext]
    D --> Q[(SQLite)]

    W[AssignmentArchiveWorker] -->|new DI scope| A[ArchiveService]
    A --> RI

    X[GlobalExceptionHandler] -. handles API exceptions .-> C
    I[HTTP Interceptor] -. maps Problem Details .-> U
```

A normal request follows this path:

1. Angular sends an HTTP request through a typed API service.
2. The controller binds and validates the request DTO.
3. The service checks application rules and calls entity methods.
4. The repository runs the EF Core query or update.
5. SQLite stores or returns the data.
6. A response DTO is returned to Angular.

### Error Handling

`GlobalExceptionHandler` uses ASP.NET Core `IExceptionHandler` and Problem Details.

| Exception | HTTP status |
|---|---:|
| `BusinessValidationException` | 400 |
| `NotFoundException` | 404 |
| `DbUpdateConcurrencyException` | 409 |
| Unexpected exception | 500 |

Validation errors use `ValidationProblemDetails`. Error responses include a trace identifier. Unexpected errors are logged, but the client receives a safe general message without stack traces, SQL details, or connection strings.

Request cancellation is not treated as an internal server error when the client has closed the request.

### Validation and Database Constraints

Validation is applied at more than one boundary:

- Request DTO Data Annotations handle API input shape and length rules.
- Services also validate DTOs because they can be called without a controller.
- Entities protect business state and UTC timestamp rules.
- Services reject a past start date for creation and for a changed date during editing. An unchanged historical start date remains valid for editing.
- EF Core configuration sets required fields, lengths, foreign keys, defaults, indexes, and delete behavior.
- EF Core value converters restore `EndDate`, `CreatedAt`, and `UpdatedAt` with `DateTimeKind.Utc` after SQLite reads them. The converter marks the existing clock value as UTC and does not shift it.
- SQLite check constraints enforce non-empty names, text lengths, and the match between `IsCompleted` and `EndDate`.
- `TaskType.Name` has a unique index.

This does not remove the need for entity rules. Database constraints protect stored data, while the entity gives clear behavior before persistence.

### Automatic Archiving

`AssignmentArchiveWorker` runs once when the API starts and then uses `PeriodicTimer` for the configured interval. The default interval is 60 minutes.

For each run, the worker:

1. Creates a new asynchronous DI scope.
2. Resolves `IArchiveService`.
3. Gets the current UTC time from `TimeProvider`.
4. Calls `IAssignmentRepository.ArchiveEligibleAsync`.
5. Logs the number of updated rows.
6. Disposes the scope.

The repository archives assignments only when they are completed, active, not suppressed, have an end date, and ended more than seven days earlier. It updates only `IsArchived` and `UpdatedAt`.

Runs are sequential inside one worker, so they do not overlap. A failed run is logged and does not stop later runs. Normal host cancellation is not logged as an error.

`TimeProvider` is also used by services and Development seed data. UTC timestamps are converted to the `Asia/Jerusalem` calendar date before date-only business rules are evaluated. This makes “today” consistent with the Hebrew interface and independent of the server time zone. It also keeps time-based behavior testable and avoids direct calls to `DateTime.UtcNow` in business code.

### AutoArchiveSuppressed

A completed assignment may be restored by a user who wants it to stay visible. Without another state value, the hourly worker would archive it again.

`AutoArchiveSuppressed` records this decision. Restore sets it to `true` only when the assignment is completed. Reopening the assignment clears it. A later manual archive is still allowed. The flag is internal and is not accepted from API requests.

### Authentication, Authorization, and CORS

JWT Bearer authentication validates the signature, issuer, audience, and token lifetime. Inbound claim mapping is disabled so the `email` claim remains available with its original name.

`MoagEmailPolicy` requires an authenticated user whose `email` claim contains `moag`, ignoring case. Only `GET /api/assignments/completed` uses this policy. This check is a course requirement and is not a suitable permission model for a real organization.

The named CORS policy `AngularClientPolicy` reads allowed origins from configuration. Development allows `http://localhost:4200`. The policy allows the required methods and the `Accept`, `Authorization`, and `Content-Type` headers. It does not use `AllowAnyOrigin` or credentials.

## Frontend Architecture

### Standalone and Feature-Based Structure

The Angular application uses standalone components. Assignment code is grouped under `features/assignments` with separate folders for components, pages, models, and services. Shared application concerns are under `core`.

Routes load the list and editor pages lazily:

- `/assignments`
- `/assignments/new`
- `/assignments/:id/edit`

### Smart and Dumb Components

`AssignmentsPageComponent` is the smart list page. It owns screen state, loads data, calls services, handles filters and action results, and opens navigation or dialogs.

Presentation components receive data through `input()` and return user actions through `output()`:

- `AssignmentsTableComponent` displays assignments and emits status, edit, archive, restore, and delete actions.
- `AssignmentFiltersComponent` displays filter controls and emits filter changes.
- `AssignmentFormComponent` owns the typed form and emits a valid request. It does not call the API.
- `DeleteAssignmentDialogComponent` handles delete confirmation only.

### Signals, Computed Values, and RxJS

Signals hold local UI state such as assignments, filters, loading flags, errors, status drafts, and busy assignment IDs. `computed()` is used for values derived from that state.

RxJS is used for HTTP and request streams. The list page converts filter state to a stream and uses `switchMap`. A newer filter request cancels the old subscription, so an older response cannot replace newer results. `takeUntilDestroyed` connects subscriptions to component lifetime.

### HTTP Services and Error Interceptor

`AssignmentService` and `TaskTypeService` keep API paths and request types in one place. They use the environment `baseUrl`.

The API error interceptor reads Problem Details responses and converts them into approved Hebrew messages. Components show these messages in the screen or with Angular Material snack bars. It does not change backend business rules.

### Typed Reactive Forms

One typed reactive form is shared by create and edit pages. It validates required fields, lengths, positive task type IDs, and dates. Creation uses the current date in Israel as the datepicker minimum. Edit mode allows an unchanged historical date but rejects a changed past date or a completed assignment start date after its end date. Date conversion keeps a `DateOnly` calendar date stable without a UTC day shift. The visible date format is `DD/MM/YYYY`.

The assignments table disables completion for an assignment whose start date is still in the future and shows a Hebrew explanation. The backend repeats the check and remains the source of truth.

Create sends `POST /api/assignments`. Edit sends `PUT /api/assignments/{id}` with the full set of editable fields. Completion, archive, and restore remain separate actions.

### Environment Configuration

- Development calls `https://localhost:7118/api/`.
- Test uses `/api/`.
- Production uses `/api/`.

The Test and Production values expect the hosting environment to route `/api/` to the backend.

### Angular Material, RTL, and Design System

The document language is Hebrew and the direction is RTL. Angular Material receives Hebrew date labels and the `he-IL` locale. Task types are displayed as אישית, עבודה, and לימודים without changing the English API values.

The central SCSS theme and design tokens define the colors, spacing, text, borders, and states. The interface uses a white base, light blue secondary areas, small dusty-pink accents, dark blue text, and system fonts that support Hebrew. Component styles use logical CSS properties where direction matters.

## Architecture Decisions

### SQLite

SQLite keeps setup simple for a local course project. It needs no separate database server and works with EF Core migrations. It is not a decision for every production workload.

### Repository Pattern

Repositories keep EF Core and query details in Infrastructure. Core services depend on interfaces and can be unit tested with Moq. The project uses focused repositories instead of a generic repository.

### Business Logic Outside Controllers

Controllers handle HTTP concerns only. Services coordinate use cases, and entities protect assignment state. This makes the rules available outside HTTP and easier to test.

### BackgroundService for Archiving

The archive rule needs a small periodic process inside one API host. `BackgroundService` and `PeriodicTimer` meet this scope without an external scheduling package.

### Signals with RxJS

Signals are simple for local Angular state and derived values. RxJS remains a good fit for HTTP, cancellation, and request streams. `switchMap` is used where the latest filter request should win.

### Shared Create and Edit Form

Create and edit have the same editable fields and validation rules. One form avoids duplicated controls and date conversion. The smart editor page chooses the correct API operation.

### Server-Side Filtering and Sorting

The API applies filters and sorting before materializing results. This keeps one source of truth and avoids loading extra rows for the browser to filter again.

### Separate Detail and Status Updates

`PUT` updates the editable assignment details. Dedicated `PATCH` endpoints update completion and archive state. This prevents a detail edit from changing `EndDate`, `IsCompleted`, or archive rules by accident.

## Testing

### Automated Backend Tests

The backend has 43 xUnit test cases. They cover:

- Assignment completion, repeated completion, reopening, archive, restore, suppression, and `UpdatedAt` behavior.
- Assignment service create, validation, missing records, status updates, filters, saves, and returned DTOs.
- Archive service use of UTC time, cancellation tokens, repository arguments, and returned row counts.
- Creation on past, current, and future dates.
- Completion before and on the start date.
- Historical edit behavior and completed-assignment date limits.
- Israel day boundaries in winter and daylight-saving time.
- UTC `DateTime` round trips through new EF Core contexts, nullable timestamps, completed edits, completion and reopening, automatic archiving, and JSON UTC markers.
- The current EF Core model has no pending schema changes after the UTC converters are applied.

Moq replaces repositories in the service tests, and `FakeTimeProvider` controls time. A separate SQLite persistence test executes the real `ExecuteUpdateAsync` archive query against an isolated temporary database and verifies its result. This focused test does not replace a full integration test suite for every repository query.

### Automated Frontend Tests

The frontend has 33 Angular/Vitest tests. They cover:

- Application creation and the main title.
- Assignment service URLs, filters, boolean values, and request bodies.
- Table status, archive, and restore events.
- Form validation, edit initialization, DateOnly conversion, date separators, segment editing, paste, blur normalization, and datepicker values.
- Creation and edit date rules, including unchanged historical dates.
- Israel day boundaries and prevention of early completion.
- Editor loading and prevention of duplicate save requests.

There is no automated browser end-to-end suite.

### API Checks with SQLite

API behavior was checked against an isolated temporary copy of SQLite. These checks covered:

- Task types, list queries, creation, update persistence, and deletion.
- Complete, repeated complete, and reopen behavior.
- Manual archive, default archive hiding, include-archive filtering, and restore.
- Combined filters and server sorting.
- Validation Problem Details, trace IDs, and not-found responses.
- CORS preflight.
- JWT results for 401, 403, and 200.
- Initial automatic archive of a test assignment older than seven days.
- Restore suppression after an archive-worker restart.
- UTC timestamp restoration from SQLite, a valid edit of a completed assignment, and a date-rule violation returning HTTP 400 instead of HTTP 500.

The temporary task and database copy were removed after the checks. The normal local database was not changed by this verification.

### Manual Browser Checks

Manual browser checks during development confirmed assignment loading, filtering by task type and completion state, deletion, and the Hebrew RTL display. Archive, restore, and status persistence were verified separately through the API and SQLite checks described above.

The browser checks were not a repeatable automated suite. A final visual and accessibility pass should still be done in the target browser before submission or deployment.

## AI-Assisted Development

AI tools were used throughout this project. The work was not presented as fully hand-written.

- ChatGPT helped break the assignment into stages, discuss requirements, and prepare detailed implementation prompts.
- Codex inspected the repository and implemented code and tests from those prompts.
- Generated code was reviewed against the assignment rules and the existing project structure.
- Manual Swagger, API, database, and browser checks were used to find integration issues.
- Problems in update requests, archive display, status persistence, date input, package commands, and Git workflow were investigated during development.
- Package vulnerability checks and secret checks were included before submission.
- Work was developed in stages with Git branches and commits, then merged into `main`.
- Architecture choices were adjusted during development, including `TimeProvider`, archive suppression, server-side filters, and the split between detail and state updates.

AI output was treated as a draft that still required code review, builds, tests, and manual checks.

## Prompt Examples

The following are short excerpts from prompts that were actually used during development. Unrelated sections were left out to keep this document short.

### 1. Backend Business Logic

Original prompt excerpt in Hebrew:

> השתמש ב-Encapsulation וב-private setters עבור שדות שמנוהלים על ידי הלוגיקה העסקית.
>
> סימון משימה כהסתיימה קובע את EndDate לזמן הנוכחי ב-UTC.
>
> סימון חוזר של משימה שכבר הסתיימה אינו משנה את תאריך הסיום המקורי.
>
> ביטול סימון הסיום מנקה את EndDate ומאפס את AutoArchiveSuppressed ל-false.
>
> בכל שינוי ממשי של הרשומה יש לעדכן את UpdatedAt. פעולות חוזרות שאינן משנות את מצב הרשומה לא ישנו את UpdatedAt.
>
> אפשר להעביר את הזמן הנוכחי כפרמטר למתודות העסקיות כדי לאפשר בדיקות יחידה דטרמיניסטיות בהמשך. אין להשתמש ישירות ב-DateTime.UtcNow בתוך הישות.

### 2. Automatic Archiving BackgroundService

Original prompt excerpt in Hebrew:

> כעת ממש את מנגנון הארכוב האוטומטי באמצעות BackgroundService.
>
> משימה תועבר אוטומטית לארכיון רק כאשר כל התנאים הבאים מתקיימים: IsCompleted = true, IsArchived = false, AutoArchiveSuppressed = false, EndDate אינו null, ועברו יותר משבעה ימים מתאריך הסיום.
>
> הרצה ראשונית בעת עליית האפליקציה. הרצה נוספת אחת לשעה. שימוש ב-PeriodicTimer וב-TimeProvider.
>
> יצירת Dependency Injection Scope חדש בכל הרצה באמצעות IServiceScopeFactory.
>
> טיפול בשגיאות כך שכשל בהרצה אחת לא יפסיק את מנגנון הארכוב. אין לסווג ביטול תקין בעת כיבוי האפליקציה כשגיאה.

### 3. Angular Smart and Dumb Components

Original prompt excerpt in Hebrew:

> ממש הפרדה ברורה בין הרכיבים הבאים:
>
> AssignmentsPageComponent – Smart Component: ניהול מצב המסך באמצעות Signals; טעינת משימות וסוגי משימות מה-Backend; ניהול פילטרים; ניהול מצבי טעינה ושגיאה; ביצוע פעולות מול ה-API.
>
> AssignmentsTableComponent – Dumb Component: אחראי לתצוגת טבלת המשימות בלבד; מקבל נתונים מה-Smart Component באמצעות input(); מחזיר אירועים באמצעות output(); אינו מבצע קריאות HTTP; אינו תלוי ישירות ב-API Services.
>
> השתמש ב-RxJS וב-switchMap בהתאם לצורך, ללא Subscriptions מקוננים.
>
> אין לבצע סינון או מיון מקביל בצד הלקוח.

## Limits and Production Preparation

- There is no complete user system. This is outside the assignment scope.
- JWT demonstrates one authorization policy. The API does not issue tokens.
- Recurring assignments do not create future assignment instances automatically.
- The archive worker has no distributed lock for multiple server instances.
- Sample data runs only in Development and only when enabled.
- Test and Production are preparation for future hosting, not complete deployed environments.
- Production must supply explicit CORS origins and JWT secrets outside source control.
- SQLite is suitable for this local project but may not fit a multi-instance production deployment.
- The project must run on a supported .NET runtime with current security fixes.
- Operational monitoring, distributed scheduling, a full identity provider, and automated browser tests are not included.

The project is suitable for the assignment and local demonstration. More work is required before real production use.
