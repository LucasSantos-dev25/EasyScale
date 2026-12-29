# EasyScale API

**High-performance project and task management API built with .NET 10, EF Core and PostgreSQL.**

EasyScale is built for task lists that grow into millions of records. Instead of walking and discarding rows with `OFFSET`, its target read path uses keyset (cursor-based) pagination, keeping query cost proportional to the requested page size rather than to page depth.

## Status

The foundation and Stage 1 CRUD are implemented. The checklist below tracks the delivery of the API:

- [x] **Foundation** — .NET 10 solution, health checks, OpenAPI/Scalar, Docker, Compose and CI
- [x] **Domain and CRUD** — workspaces, projects and tasks with validation, migrations and ProblemDetails errors
- [ ] **Authentication and authorization** — JWT, refresh tokens and workspace roles
- [ ] **Offset baseline** — page-based listing kept as the comparison baseline
- [ ] **Bulk seed** — reproducible datasets with millions of tasks
- [ ] **Keyset pagination** — opaque cursors, composite indexes and filtered listings
- [ ] **Benchmark evidence** — execution plans, k6 scenarios and measured results
- [ ] **Search and insights** — full-text search and aggregation endpoints
- [ ] **Caching and protection** — Redis cache-aside, rate limiting and response compression
- [ ] **Observability** — structured logs, OpenTelemetry traces and metrics
- [ ] **Quality gate** — coverage reporting in CI (integration tests already run against PostgreSQL in CI)

## Architecture

EasyScale is a single deployable API organized by technical layer. Each request moves in one direction, and each layer has a single responsibility:

```mermaid
flowchart LR
    Client([Client]) --> Controllers
    Controllers --> Services
    Services --> Repositories
    Repositories --> DbContext[EF Core DbContext]
    DbContext --> Postgres[(PostgreSQL)]
```

- **Controllers** handle HTTP concerns and delegate use cases to services.
- **Services** enforce business rules, validation and orchestration.
- **Repositories** build queries and encapsulate data access; `IUnitOfWork` commits changes.
- **DTOs and validators** define the public contract and reject invalid input at the boundary.
- **Data** holds the EF Core model, configurations and migrations.
- **Middleware** converts exceptions into RFC 9457 `ProblemDetails` responses.

The dependency rules and trade-offs are recorded in [ADR 0001](docs/adr/0001-package-by-layer.md) and [ADR 0002](docs/adr/0002-persistence-and-errors.md).

### Domain model

```text
Workspace 1──* Project 1──* TaskItem
    │                          │
    └──* WorkspaceMember *──── User (optional assignee)
```

- **Workspace** groups projects. `User` and `WorkspaceMember` are already part of the schema for the future authentication stage, but have no endpoints yet.
- **Project** belongs to one workspace and its name is unique within that workspace.
- **TaskItem** belongs to a project (and carries the workspace identifier for future querying), has a status, a priority, an optional assignee and an optional due date.
- Deletes cascade: removing a workspace removes its projects and tasks; removing a project removes its tasks.

### Business rules

- Text fields are trimmed; optional descriptions that contain only whitespace are stored as `null`.
- Workspace and project names are required and limited to 120 characters; descriptions are limited to 1000 characters.
- Task titles are required and limited to 200 characters; descriptions are limited to 4000 characters.
- A project name must be unique within its workspace. The service returns `409 Conflict` and a database unique index protects the rule under concurrent writes. The comparison is case-sensitive, matching PostgreSQL's default equality.
- New tasks always start with status `Todo`; priority defaults to `Medium`. Updating a task replaces all fields, including status, priority, assignee and due date.
- An optional task assignee must reference an existing user; otherwise the API returns `404 Not Found`.
- Enums are exchanged as camelCase strings (`todo`, `inProgress`, `review`, `done`; `low`, `medium`, `high`, `critical`).

### Task listing flow

Current list endpoints return full collections: workspaces and projects are ordered by name, and tasks are ordered newest first by `(createdAt DESC, id DESC)`. The index `(project_id, created_at DESC, id DESC)` is already in place for the pagination stage.

The planned task-listing flow has two query modes:

| Mode | Behavior | Purpose |
| --- | --- | --- |
| Offset | `OFFSET n LIMIT pageSize` with a total count | Baseline for comparison and page-number navigation |
| Keyset | `(created_at, id) < (lastCreatedAt, lastId)` with a matching index | Stable, constant-cost pagination on deep pages |

The cursor will be opaque, versioned and validated before it reaches the database. A page will be fetched with `limit + 1` rows so the API can report whether another page exists. Every ordering includes the task identifier as a deterministic tie-breaker. Cursors intentionally do not support jumping to an arbitrary page number.

The planned task-list contract is:

```json
{
  "items": [],
  "pageInfo": {
    "nextCursor": "eyJ2IjoxLCJjIjoiMjAyNi0xMi0yOVQxMjowMDowMFoiLCJpIjoiLi4uIn0",
    "hasNextPage": true,
    "limit": 20
  }
}
```

## Tech stack

| Area | Choice |
| --- | --- |
| Runtime | .NET 10 (LTS), C# 14 |
| Web | ASP.NET Core Web API with Controllers |
| Data | EF Core 10, Npgsql, PostgreSQL 18 |
| Cache | Redis 8 (optional Compose profile, not used by the API yet) |
| Validation | FluentValidation 12 |
| API docs | Microsoft.AspNetCore.OpenApi + Scalar |
| Tests | xUnit, Shouldly, NSubstitute, WebApplicationFactory, PostgreSQL test database |
| Quality | `.editorconfig`, .NET analyzers, `dotnet format`, GitHub Actions |
| Load and query analysis | k6, `EXPLAIN (ANALYZE, BUFFERS)`, BenchmarkDotNet (planned) |

## Project layout

```text
EasyScale/
├── .github/workflows/ci.yml
├── docker/
│   └── Dockerfile
├── docs/
│   └── adr/
│       ├── 0001-package-by-layer.md
│       └── 0002-persistence-and-errors.md
├── src/
│   └── EasyScale.Api/
│       ├── Common/
│       ├── Controllers/
│       ├── Data/
│       │   ├── Configurations/
│       │   └── Migrations/
│       ├── DTOs/
│       ├── Exceptions/
│       ├── Extensions/
│       ├── HealthChecks/
│       ├── Mappings/
│       ├── Middleware/
│       ├── Models/
│       ├── Properties/
│       ├── Repositories/
│       ├── Services/
│       ├── Validators/
│       ├── Program.cs
│       ├── appsettings.json
│       └── appsettings.Development.json
├── tests/
│   ├── EasyScale.IntegrationTests/
│   └── EasyScale.UnitTests/
├── .dockerignore
├── .editorconfig
├── .env.example
├── compose.yaml
├── Directory.Build.props
├── Directory.Packages.props
├── EasyScale.sln
├── dotnet-tools.json
└── global.json
```

## Running locally

### Prerequisites

- Docker Engine with Compose v2 (Docker Desktop or Docker Engine on Linux) for the containerized stack.
- .NET 10 SDK only if you want to build or run without Docker.
- A reachable PostgreSQL server for manual runs; the default connection string expects `easyscale`/`easyscale` on `localhost:5432`.

### Start the stack with Docker Compose

```bash
# Optional: override ports or credentials for your environment.
cp .env.example .env

docker compose up --build
```

| Service | Address | Notes |
| --- | --- | --- |
| API | `http://localhost:8080` | Built from `docker/Dockerfile`; runs as `Development` and applies migrations on startup |
| PostgreSQL | `localhost:5432` | Database, user and password default to `easyscale` |
| Redis | `localhost:6379` | Optional; enabled with the `cache` profile |

Useful commands:

```bash
# Include Redis (not required by the API yet).
docker compose --profile cache up --build

# Follow API logs.
docker compose logs -f api

# Stop the stack and keep the database volume.
docker compose down

# Stop the stack and remove the database volume as well.
docker compose down -v
```

The first API start waits for PostgreSQL to pass its `pg_isready` health check. Database data is stored in the named volume `postgres_data`; Redis data is stored in `redis_data`.

### Run the API without Docker

Start a PostgreSQL instance that matches the default connection string in `src/EasyScale.Api/appsettings.json`, then run:

```bash
dotnet restore
dotnet run --project src/EasyScale.Api
```

The API listens on `http://localhost:5080` with the `http` launch profile. In `Development` the API applies pending EF Core migrations automatically on startup. Override the connection string when your database is elsewhere:

```bash
# Linux/macOS
ConnectionStrings__Postgres="Host=localhost;Port=5432;Database=easyscale;Username=easyscale;Password=easyscale" \
  dotnet run --project src/EasyScale.Api
```

```powershell
# Windows PowerShell
$env:ConnectionStrings__Postgres = "Host=localhost;Port=5432;Database=easyscale;Username=easyscale;Password=easyscale"
dotnet run --project src/EasyScale.Api
```

### Database migrations

Migrations live in `src/EasyScale.Api/Data/Migrations`. In `Development`, `Database.MigrateAsync()` runs during startup. In other environments apply migrations explicitly before starting the API:

```bash
dotnet tool restore
dotnet tool run dotnet-ef database update \
  --project src/EasyScale.Api \
  --startup-project src/EasyScale.Api
```

To add a migration after changing the model:

```bash
dotnet tool run dotnet-ef migrations add <MigrationName> \
  --project src/EasyScale.Api \
  --startup-project src/EasyScale.Api \
  --output-dir Data/Migrations
```

`AppDbContextFactory` reads `ConnectionStrings:Postgres` from configuration (environment variables override `appsettings.json`) so design-time commands do not execute `Program`.

### Configuration

| Setting | Default | Description |
| --- | --- | --- |
| `ConnectionStrings__Postgres` | `Host=localhost;Port=5432;Database=easyscale;Username=easyscale;Password=easyscale` | PostgreSQL connection string used by the API |
| `ASPNETCORE_ENVIRONMENT` | `Development` in Compose and launch profile | `Development` exposes OpenAPI/Scalar and applies migrations on startup |
| `API_PORT` | `8080` | Host port mapped to the API container |
| `POSTGRES_PORT` | `5432` | Host port mapped to PostgreSQL |
| `REDIS_PORT` | `6379` | Host port mapped to Redis when the `cache` profile is active |
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | `easyscale` | Credentials created by the PostgreSQL container |
| `EASYSCALE_TEST_CONNECTION` | `Host=localhost;Port=5432;Database=easyscale_test;Username=easyscale;Password=easyscale` | Database used by integration tests only |

The values in `.env.example` and `appsettings.json` are local development defaults. Do not reuse them in a deployed environment.

## API endpoints

### Service endpoints

| Method | Endpoint | Availability | Description |
| --- | --- | --- | --- |
| `GET` | `/` | All environments | Service metadata and links |
| `GET` | `/health/live` | All environments | Liveness probe; does not touch external dependencies |
| `GET` | `/health/ready` | All environments | Readiness probe; runs `SELECT 1` against PostgreSQL |
| `GET` | `/openapi/v1.json` | Development | OpenAPI document |
| `GET` | `/scalar/v1` | Development | Scalar API reference |

### Workspaces

| Method | Endpoint | Description |
| --- | --- | --- |
| `GET` | `/api/v1/workspaces` | List workspaces ordered by name |
| `GET` | `/api/v1/workspaces/{id}` | Get a workspace |
| `POST` | `/api/v1/workspaces` | Create a workspace |
| `PUT` | `/api/v1/workspaces/{id}` | Update name and description |
| `DELETE` | `/api/v1/workspaces/{id}` | Delete a workspace, its projects and their tasks |

### Projects

| Method | Endpoint | Description |
| --- | --- | --- |
| `GET` | `/api/v1/workspaces/{workspaceId}/projects` | List projects in a workspace ordered by name |
| `POST` | `/api/v1/workspaces/{workspaceId}/projects` | Create a project in a workspace |
| `GET` | `/api/v1/projects/{id}` | Get a project |
| `PUT` | `/api/v1/projects/{id}` | Update name and description |
| `DELETE` | `/api/v1/projects/{id}` | Delete a project and its tasks |

### Tasks

| Method | Endpoint | Description |
| --- | --- | --- |
| `GET` | `/api/v1/projects/{projectId}/tasks` | List tasks in a project, newest first (not paginated yet) |
| `POST` | `/api/v1/projects/{projectId}/tasks` | Create a task; status always starts as `Todo` |
| `GET` | `/api/v1/tasks/{id}` | Get a task |
| `PUT` | `/api/v1/tasks/{id}` | Replace title, description, status, priority, assignee and due date |
| `DELETE` | `/api/v1/tasks/{id}` | Delete a task |

### Examples

```bash
# Create a workspace.
curl -X POST http://localhost:8080/api/v1/workspaces \
  -H "Content-Type: application/json" \
  -d '{"name":"Platform","description":"Core platform work"}'

# Create a project inside the workspace.
curl -X POST http://localhost:8080/api/v1/workspaces/<workspaceId>/projects \
  -H "Content-Type: application/json" \
  -d '{"name":"Launch","description":"First release"}'

# Create a task inside the project.
curl -X POST http://localhost:8080/api/v1/projects/<projectId>/tasks \
  -H "Content-Type: application/json" \
  -d '{"title":"Ship release","priority":"high","dueDate":"2027-01-15T12:00:00Z"}'
```

A create-task response looks like:

```json
{
  "id": "01a2c037-5738-7bf0-883e-1583f35f1fdd",
  "workspaceId": "01a2c037-5738-7b10-9a10-1e9b8d7c6f50",
  "projectId": "01a2c037-5738-7b20-8f41-2c3d4e5f6a70",
  "title": "Ship release",
  "description": null,
  "status": "todo",
  "priority": "high",
  "assigneeId": null,
  "dueDate": "2027-01-15T12:00:00+00:00",
  "createdAt": "2026-12-29T12:00:00.123456+00:00",
  "updatedAt": "2026-12-29T12:00:00.123456+00:00"
}
```

`PUT /api/v1/tasks/{id}` replaces the whole task representation and requires `title`, `description`, `status`, `priority`, `assigneeId` and `dueDate`:

```json
{
  "title": "Ship release",
  "description": null,
  "status": "inProgress",
  "priority": "critical",
  "assigneeId": "01a2c037-5738-7b30-8c52-3d4e5f6a7b80",
  "dueDate": "2027-01-20T18:00:00Z"
}
```

Successful deletes return `204 No Content`.

### Error responses

Errors follow RFC 9457 and use `Content-Type: application/problem+json`:

| Status | When | Body |
| --- | --- | --- |
| `400` | Request validation fails | `ValidationProblemDetails` with `errors` keyed by camelCase property names |
| `404` | Resource does not exist, or a referenced workspace, project or assignee does not exist | `ProblemDetails` with `Resource not found` |
| `409` | Duplicate project name in a workspace, or a constraint conflict under concurrent writes | `ProblemDetails` with `Conflict` |
| `500` | Unexpected failure | Generic `ProblemDetails`; details are logged, not returned |

Every error response includes `traceId` in `extensions`. Example:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Resource not found",
  "status": 404,
  "detail": "Workspace '01a2c037-5738-7bf0-883e-1583f35f1fdd' was not found.",
  "instance": "/api/v1/workspaces/01a2c037-5738-7bf0-883e-1583f35f1fdd",
  "traceId": "0HN8V9K2Q3J4U:00000001"
}
```

## Testing

```bash
# Unit tests only (no database needed).
dotnet test tests/EasyScale.UnitTests/EasyScale.UnitTests.csproj

# Full suite. Integration tests need a reachable PostgreSQL database.
EASYSCALE_TEST_CONNECTION="Host=localhost;Port=5432;Database=easyscale_test;Username=easyscale;Password=easyscale" \
  dotnet test EasyScale.sln
```

- **Unit tests** cover request validators and service rules with NSubstitute, real FluentValidation validators and a fixed `TimeProvider`.
- **Integration tests** use `WebApplicationFactory<Program>` with the `Development` environment, the real PostgreSQL provider and the real migrations. The shared fixture applies migrations once and truncates `task_items`, `projects`, `workspace_members`, `workspaces` and `users` before each test. They cover health and documentation endpoints, workspace/project/task CRUD, validation errors, conflicts, missing references, cascade deletes, enum JSON casing, task ordering and assignee validation.
- The integration database defaults to `Host=localhost;Port=5432;Database=easyscale_test;Username=easyscale;Password=easyscale` and can be overridden with `EASYSCALE_TEST_CONNECTION`.
- To prepare a local test database:

```sql
CREATE ROLE easyscale LOGIN PASSWORD 'easyscale';
CREATE DATABASE easyscale_test OWNER easyscale;
```

## Docker details

The container setup is split between `docker/Dockerfile`, `.dockerignore` and `compose.yaml`.

**`docker/Dockerfile`**

- Multi-stage build: SDK image for restore and publish, ASP.NET runtime image for the final artifact.
- Project files and `Directory.Packages.props` are copied before the source so NuGet restore is cached independently of code changes.
- `dotnet publish` runs in `Release` mode and produces the runtime artifact under `/app/publish`.
- The runtime image excludes the SDK, build outputs and source code.
- The process runs as the non-root `$APP_UID` user provided by the official .NET images.
- The container listens on port `8080` over HTTP; TLS termination belongs in front of the container.
- `.dockerignore` keeps Git metadata, tests, documentation, local env files and build outputs out of the build context.

**`compose.yaml`**

- `postgres` uses `postgres:18-alpine` with a named volume mounted at `/var/lib/postgresql`, the volume location used by PostgreSQL 18+ images, and a `pg_isready` health check.
- `api` is built from `docker/Dockerfile`, receives the database connection string through the environment and starts only after PostgreSQL is healthy. It runs with `ASPNETCORE_ENVIRONMENT=Development`, so pending migrations are applied on startup and OpenAPI/Scalar are available.
- `redis` uses `redis:8-alpine` and is isolated behind the optional `cache` profile so it does not consume resources before caching is introduced.
- Named volumes preserve database and cache data across container restarts; `docker compose down -v` resets them.

## Development workflow

```bash
# Restore packages and local tools.
dotnet restore
dotnet tool restore

# Build the solution.
dotnet build EasyScale.sln

# Run all tests (requires the test database described above).
dotnet test EasyScale.sln

# Verify formatting and analyzer rules.
dotnet format EasyScale.sln --verify-no-changes
```

The GitHub Actions workflow runs restore, format verification, build and tests on pushes and pull requests targeting `main` and `dev`. Tests run against a `postgres:18-alpine` service container. Analyzer warnings and formatting differences fail the build.

Commits follow Conventional Commits in English, for example `feat(tasks): add cursor pagination endpoint`. The `main` branch keeps a linear history through rebase merges.

## Architecture decisions

Architecture Decision Records live in [`docs/adr`](docs/adr):

- [ADR 0001 — Package by layer in a single API project](docs/adr/0001-package-by-layer.md)
- [ADR 0002 — EF Core repositories and ProblemDetails error handling](docs/adr/0002-persistence-and-errors.md)
