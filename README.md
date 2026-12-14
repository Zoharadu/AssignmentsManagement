# Assignments Management

Assignments Management is a full-stack task management application. It provides a Hebrew RTL user interface, an ASP.NET Core Web API, and a local SQLite database.

## Features

- Create, view, update, and delete assignments.
- Filter assignments by task type and completion status.
- Include or hide archived assignments.
- Mark assignments as completed or reopen them.
- Require new assignments to start today or later, using the calendar date in Israel.
- Prevent completion before the assignment start date.
- Archive and restore assignments manually.
- Archive eligible completed assignments automatically after more than seven days.
- Keep a manually restored completed assignment outside the archive until its status changes or it is archived again.
- Use Personal, Work, and Study task types.
- Use a Hebrew RTL Angular Material interface with Israeli date formatting.
- Return consistent Problem Details responses for API errors.
- Protect the completed-assignments endpoint with a JWT policy used for course demonstration.
- Load optional sample data in Development.

## Technology

The versions below are the versions used by the current project and final verification environment.

| Area | Technology | Version |
|---|---|---:|
| Backend | .NET / ASP.NET Core | 10.0 |
| Data access | Entity Framework Core | 10.0.12 |
| Database | SQLite | EF Core SQLite 10.0.12 |
| Authentication | ASP.NET Core JWT Bearer | 10.0.12 |
| API documentation | Swashbuckle | 11.0.1 |
| Backend tests | xUnit | 2.9.3 |
| Test doubles | Moq | 4.21.0 |
| Frontend | Angular | 21.2.x |
| UI components | Angular Material / CDK | 21.2.14 |
| Reactive programming | RxJS | 7.8.2 |
| Language | TypeScript | 5.9.3 |
| Frontend tests | Vitest | 4.1.12 |
| Package manager | npm | 11.17.0 |

Final checks used .NET SDK 10.0.401, .NET runtime 10.0.12, and Node.js 24.19.0.

## Prerequisites

- Git.
- .NET SDK 10.0.x.
- A supported and patched .NET 10 runtime. The project was checked with runtime 10.0.12.
- Node.js compatible with Angular 21. The project was checked with Node.js 24.19.0.
- npm 11.x.
- The `dotnet-ef` tool, version 10.0.12, for creating the database from migrations.

Install the EF Core CLI only if it is not already available:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.12
```

## Repository Structure

```text
AssignmentsManagement/
|-- Backend/
|   `-- Assignments.Api/
|       |-- Assignments.Api/             ASP.NET Core host, controllers, configuration
|       |-- Assignments.Core/            Entities, DTOs, interfaces, and services
|       |-- Assignments.Infrastructure/  EF Core, SQLite, migrations, and repositories
|       |-- Assignments.UnitTests/       Backend unit tests
|       `-- Assignments.Api.slnx
|-- Frontend/                             Angular application and frontend tests
|-- ARCHITECTURE_AND_AI.md
`-- README.md
```

## Clone the Repository

```powershell
git clone https://github.com/Zoharadu/AssignmentsManagement.git
cd AssignmentsManagement
```

## Backend Setup

Restore and build the backend from the solution directory:

```powershell
cd Backend/Assignments.Api
dotnet restore Assignments.Api.slnx
dotnet build Assignments.Api.slnx
```

### Create the Local Database

The SQLite database is not stored in the repository. Apply the existing EF Core migration before the first run:

```powershell
dotnet ef database update --project Assignments.Infrastructure/Assignments.Infrastructure.csproj --startup-project Assignments.Api/Assignments.Api.csproj
```

This creates `assignments.db` in the API working directory. The application does not call `EnsureCreated` and does not apply migrations automatically.

### Run the API

```powershell
dotnet run --project Assignments.Api/Assignments.Api.csproj --launch-profile https
```

The HTTPS development profile uses:

- API: `https://localhost:7118`
- Swagger UI: `https://localhost:7118/swagger`
- Optional HTTP address: `http://localhost:5218`

If the local HTTPS certificate is not trusted, run `dotnet dev-certs https --trust` or use the HTTP profile for direct API work. The Angular Development environment is configured for the HTTPS address.

## Development Seed Data

Development seed data is controlled by `SeedData:Enabled`.

- It is enabled in `appsettings.Development.json`.
- It only runs when the API environment is Development.
- It uses the existing Personal, Work, and Study task types.
- It adds up to 20 sample assignments with different dates, states, descriptions, and recurring values.
- It includes completed, active, archived, recent, old, and manually restored examples.
- It checks known seed names before adding data, so repeated runs do not create another seed set.
- It does not delete or overwrite unrelated assignments created by a user.
- It runs before the automatic archive worker starts its first archive operation.

Set `SeedData:Enabled` to `false` to run without sample assignments. No migration is required for the sample data.

## Frontend Setup

Open another terminal from the repository root:

```powershell
cd Frontend
npm ci
npm start
```

Open `http://localhost:4200`. The Development build calls `https://localhost:7118/api/`.

The UI is in Hebrew and uses RTL layout. Dates are shown as `DD/MM/YYYY`. Task type values remain in English in the API and are translated only for display.

## Business Date Rules

The application uses `Asia/Jerusalem` to determine the business date. It does not depend on the server or browser local time zone.

- A new assignment must start today or in the future.
- An assignment may be completed on its start date, but not before it.
- An old assignment can be edited without changing its original start date.
- If the start date is changed, the new value must be today or later.
- A completed assignment cannot be moved to a start date after its existing completion date.

The backend is the source of truth. The Angular datepicker and form apply the same rules to give earlier feedback.

SQLite does not preserve `DateTimeKind`. EF Core converters restore `EndDate`, `CreatedAt`, and `UpdatedAt` as UTC when data is read, without changing the stored date or time.

## Environments

| Environment | Backend behavior | Frontend API URL |
|---|---|---|
| Development | Swagger and sample seed data are enabled. CORS allows `http://localhost:4200`. | `https://localhost:7118/api/` |
| Test | Prepared for test hosting. No separate deployed backend is included. | `/api/` |
| Production | Swagger and sample seed data are disabled. Allowed CORS origins and JWT secrets must be supplied outside source control. | `/api/` |

The Test and Production settings are build configurations, not complete deployment definitions. A host or reverse proxy must route `/api/` to the backend.

Frontend environment commands:

```powershell
npm run build:development
npm run build:test
npm run build:production
```

## Tests

Run backend tests:

```powershell
cd Backend/Assignments.Api
dotnet test Assignments.Api.slnx
```

Run frontend tests:

```powershell
cd Frontend
npm test -- --watch=false
```

The current suite contains 43 backend tests and 33 frontend tests. The backend tests cover entity rules, Israel business-date boundaries, Core services, UTC timestamp persistence through SQLite, and the EF Core migration model check. They use xUnit, Moq, and `FakeTimeProvider`. The frontend tests cover the application shell, HTTP request contracts, table events, date rules, form validation and date conversion, editable date segments, and editor loading and save behavior.

## API Endpoints

| Method | Route | Purpose | Success |
|---|---|---|---:|
| GET | `/api/assignments` | Get assignments with optional filters | 200 |
| GET | `/api/assignments/{id}` | Get one assignment | 200 |
| GET | `/api/assignments/completed` | Get completed assignments; requires `MoagEmailPolicy` | 200 |
| POST | `/api/assignments` | Create an assignment | 201 |
| PUT | `/api/assignments/{id}` | Replace editable assignment details | 200 |
| PATCH | `/api/assignments/{id}/status` | Change completion status | 200 |
| PATCH | `/api/assignments/{id}/archive` | Archive an assignment | 200 |
| PATCH | `/api/assignments/{id}/restore` | Restore an assignment | 200 |
| DELETE | `/api/assignments/{id}` | Delete an assignment | 204 |
| GET | `/api/task-types` | Get task types | 200 |

`GET /api/assignments` supports these query parameters:

- `includeArchived`: include archived assignments; default is `false`.
- `taskTypeId`: optional task type identifier.
- `isCompleted`: optional completion status.

`PUT` updates assignment details such as the name, date, type, description, and recurring flag. The separate `PATCH` endpoints change completion or archive state.

## Test the JWT Authorization Policy

Only `GET /api/assignments/completed` requires a token. The policy requires an authenticated user with an `email` claim that contains `moag`, using a case-insensitive check. This is a specific course requirement, not a recommended authorization design for a real organization.

Create a local development token from the API project directory:

```powershell
cd Backend/Assignments.Api/Assignments.Api
dotnet user-jwts create --scheme Bearer --issuer Assignments.Api --audience Assignments.AngularClient --claim "email=student.moag@example.com" --valid-for 1h
```

The command creates a local signing key in .NET User Secrets and prints a token. Do not store the token or signing key in the repository.

Start the API, open Swagger, select **Authorize**, and paste the token only. Swagger adds the `Bearer` prefix.

Expected results:

1. Call the endpoint without a token: `401 Unauthorized`.
2. Create a valid token with an email that does not contain `moag`: `403 Forbidden`.
3. Use the token from the example above: `200 OK`.

The main Angular CRUD screens use the public assignments endpoint and do not require a login.

## Configuration Notes

- `ConnectionStrings:DefaultConnection` controls the SQLite file location.
- `ArchiveSettings:Enabled` enables or disables automatic archiving.
- `ArchiveSettings:CheckIntervalMinutes` must be greater than zero. The default is 60.
- `Cors:AllowedOrigins` must contain every allowed frontend origin in deployed environments.
- JWT issuer, audience, and signing keys must be supplied through secure environment configuration. Signing keys must not be added to committed appsettings files.

## Known Limits and Design Assumptions

- The project has no full user registration, login, or token issuing system.
- JWT is used only to demonstrate one authorization policy.
- Recurring assignments store a flag but do not generate future assignment instances.
- The automatic archive worker has no distributed lock. Multiple API instances could run it at the same time.
- Development seed data is not used outside Development.
- Test and Production are prepared configurations, not complete deployments.
- A focused SQLite persistence test executes the EF Core `ExecuteUpdateAsync` archive query against an isolated temporary database. The test verifies the archive result and UTC timestamp restoration.
- There is no automated browser end-to-end test suite.
- Use a supported and security-patched .NET runtime and keep dependencies reviewed before deployment.

This is a course assignment and should not be presented as a complete production system.
