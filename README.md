# EasyScale API

**High-performance project and task management API built with .NET 10, EF Core and PostgreSQL.**

EasyScale is built for task lists that grow into millions of records. Instead of walking and discarding rows with `OFFSET`, its primary read path uses keyset (cursor-based) pagination, keeping query cost proportional to the requested page size rather than to page depth.

## Status

The project foundation is in place. The checklist below tracks the delivery of the API:

- [x] **Foundation** — .NET 10 solution, health checks, OpenAPI/Scalar, Docker, Compose and CI
- [ ] **Domain and CRUD** — workspaces, projects and tasks with validation and migrations
- [ ] **Authentication and authorization** — JWT, refresh tokens and workspace roles
- [ ] **Offset baseline** — page-based listing kept as the comparison baseline
- [ ] **Bulk seed** — reproducible datasets with millions of tasks
- [ ] **Keyset pagination** — opaque cursors, composite indexes and filtered listings
- [ ] **Benchmark evidence** — execution plans, k6 scenarios and measured results
- [ ] **Search and insights** — full-text search and aggregation endpoints
- [ ] **Caching and protection** — Redis cache-aside, rate limiting and response compression
- [ ] **Observability** — structured logs, OpenTelemetry traces and metrics
- [ ] **Quality gate** — Testcontainers integration suite and coverage reporting in CI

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
- **Services** enforce business rules, authorization and orchestration.
- **Repositories** build queries and encapsulate data access, including cursor pagination.
- **DTOs and validators** define the public contract and reject invalid input at the boundary.
- **Data** holds the EF Core model, configurations and migrations.

The dependency rules and trade-offs are recorded in [ADR 0001](docs/adr/0001-package-by-layer.md). At this stage, only the service metadata, health and API documentation endpoints are implemented.

### Task listing flow

The main task-listing flow is designed around two query modes:

| Mode | Behavior | Purpose |
| --- | --- | --- |
| Offset | `OFFSET n LIMIT pageSize` with a total count | Baseline for comparison and page-number navigation |
| Keyset | `(created_at, id) < (lastCreatedAt, lastId)` with a matching index | Stable, constant-cost pagination on deep pages |

The cursor is opaque, versioned and validated before it reaches the database. A page is fetched with `limit + 1` rows so the API can report whether another page exists. Every ordering includes the task identifier as a deterministic tie-breaker. Cursors intentionally do not support jumping to an arbitrary page number.

The task-list contract is planned as:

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
| Data | EF Core, Npgsql, PostgreSQL 18 |
| Cache | Redis 8 (optional Compose profile) |
| Validation | FluentValidation |
| API docs | Microsoft.AspNetCore.OpenApi + Scalar |
| Tests | xUnit, Shouldly, NSubstitute, WebApplicationFactory, Testcontainers |
| Quality | `.editorconfig`, .NET analyzers, `dotnet format`, GitHub Actions |
| Load and query analysis | k6, `EXPLAIN (ANALYZE, BUFFERS)`, BenchmarkDotNet |

## Project layout

```text
EasyScale/
├── .github/workflows/ci.yml
├── docker/
│   └── Dockerfile
├── docs/
│   └── adr/
├── src/
│   └── EasyScale.Api/
│       ├── HealthChecks/
│       ├── Properties/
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
└── global.json
```

As the API grows, feature folders such as `Controllers`, `Services`, `Repositories`, `Models`, `DTOs`, `Validators`, `Mappings` and `Data` will be added under `src/EasyScale.Api`.

## Running locally

### Prerequisites

- Docker Engine with Compose v2 (Docker Desktop or Docker Engine on Linux) for the containerized stack.
- .NET 10 SDK only if you want to build or run without Docker.

### Start the stack with Docker Compose

```bash
# Optional: override ports or credentials for your environment.
cp .env.example .env

docker compose up --build
```

| Service | Address | Notes |
| --- | --- | --- |
| API | `http://localhost:8080` | Built from `docker/Dockerfile` |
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

The API listens on `http://localhost:5080` with the `http` launch profile. Override the connection string when your database is elsewhere:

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

### Configuration

| Setting | Default | Description |
| --- | --- | --- |
| `ConnectionStrings__Postgres` | `Host=localhost;Port=5432;Database=easyscale;Username=easyscale;Password=easyscale` | PostgreSQL connection string used by the API |
| `ASPNETCORE_ENVIRONMENT` | `Development` in Compose and launch profile | `Development` exposes OpenAPI and Scalar |
| `API_PORT` | `8080` | Host port mapped to the API container |
| `POSTGRES_PORT` | `5432` | Host port mapped to PostgreSQL |
| `REDIS_PORT` | `6379` | Host port mapped to Redis when the `cache` profile is active |
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | `easyscale` | Credentials created by the PostgreSQL container |

The values in `.env.example` and `appsettings.json` are local development defaults. Do not reuse them in a deployed environment.

## API endpoints

| Method | Endpoint | Availability | Description |
| --- | --- | --- | --- |
| `GET` | `/` | All environments | Service metadata and links |
| `GET` | `/health/live` | All environments | Liveness probe; does not touch external dependencies |
| `GET` | `/health/ready` | All environments | Readiness probe; runs `SELECT 1` against PostgreSQL |
| `GET` | `/openapi/v1.json` | Development | OpenAPI document |
| `GET` | `/scalar/v1` | Development | Scalar API reference |

Example:

```bash
curl http://localhost:8080/health/live
# Healthy

curl http://localhost:8080/health/ready
# Healthy when PostgreSQL is reachable

curl http://localhost:8080/
# {"name":"EasyScale API","version":"v1","documentation":"/scalar/v1","health":{...}}
```

Unhandled errors are returned as RFC 9457 `ProblemDetails` responses. Errors that occur only in development include the exception details provided by the ASP.NET Core problem details service.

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
- `api` is built from `docker/Dockerfile`, receives the database connection string through the environment and starts only after PostgreSQL is healthy.
- `redis` uses `redis:8-alpine` and is isolated behind the optional `cache` profile so it does not consume resources before caching is introduced.
- Named volumes preserve database and cache data across container restarts; `docker compose down -v` resets them.

## Development workflow

```bash
# Restore packages.
dotnet restore

# Build the solution.
dotnet build EasyScale.sln

# Run all tests.
dotnet test EasyScale.sln

# Verify formatting and analyzer rules.
dotnet format EasyScale.sln --verify-no-changes
```

The GitHub Actions workflow runs restore, format verification, build and tests on pushes to `main` and on pull requests.

Commits follow Conventional Commits in English, for example `feat(tasks): add cursor pagination endpoint`. The `main` branch keeps a linear history through rebase merges.

## Architecture decisions

Architecture Decision Records live in [`docs/adr`](docs/adr):

- [ADR 0001 — Package by layer in a single API project](docs/adr/0001-package-by-layer.md)
