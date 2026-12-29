# ADR 0002: EF Core repositories and ProblemDetails error handling

- **Status:** Accepted
- **Date:** 2026-12-29

## Context

Stage 1 introduces the core domain (workspaces, projects and tasks) and its HTTP contract. The project needs a persistence approach, a migration workflow, a validation strategy and a consistent error format before read-heavy pagination features are added.

## Decision

### Persistence and domain modeling

- Use EF Core 10 with Npgsql against PostgreSQL 18. The model is configured with one `IEntityTypeConfiguration` per entity.
- Tables and columns use snake_case names. Timestamps use `timestamp with time zone` (`DateTimeOffset`). Enums are stored as strings. Primary keys are UUIDv7 generated in the application (`Guid.CreateVersion7()`), mapped with `ValueGeneratedNever()`.
- Entities have private setters and static factories, so an object cannot be created in an invalid state from application code. Timestamps come from an injected `TimeProvider`.
- Repositories are specific to each aggregate instead of a generic repository. `IUnitOfWork` exposes `SaveChangesAsync` and is implemented by `AppDbContext`. Services depend on repository interfaces and never on `AppDbContext`; controllers depend only on services.
- DTO mapping is manual and lives in `Mappings`. Entities are never serialized directly.
- Foreign keys cascade on delete: deleting a workspace removes its projects and tasks, and deleting a project removes its tasks. PostgreSQL supports the multiple cascade paths from workspaces to tasks.

### Validation and error contract

- Request validation uses FluentValidation validators that are invoked by services before any business rule or database call. `ValidationException` is mapped to a `400` `ValidationProblemDetails` response whose keys are camelCase property names.
- Business rules that depend on stored state are enforced in services: a project name must be unique within its workspace (`409`), referenced workspace/project/assignee must exist (`404`). Database unique and foreign-key constraints remain as a concurrency backstop; their violations are mapped to `409`.
- A custom `ExceptionHandlingMiddleware` converts exceptions into RFC 9457 `ProblemDetails` responses with `traceId` in `extensions`. Validation problems are serialized using their runtime type so the `errors` dictionary is preserved. Server errors are logged with the exception; client errors are logged as warnings.

### Migrations

- Migrations are committed under `Data/Migrations`. The initial migration creates `users`, `workspaces`, `workspace_members`, `projects` and `task_items`; user and membership tables exist for the future authentication stage.
- Migrations run automatically on startup only in `Development`. Other environments apply them as an explicit deployment step (`dotnet ef database update`).
- `AppDbContextFactory` implements `IDesignTimeDbContextFactory` so `dotnet ef` does not have to execute `Program`.

### Testing

- Unit tests cover validators and services with NSubstitute and a fixed `TimeProvider`.
- Integration tests use `WebApplicationFactory` against a real PostgreSQL database. The fixture applies migrations once and truncates all tables before each test. A shared collection fixture keeps tests deterministic without Testcontainers; the same approach runs in CI with a PostgreSQL 18 service container.

## Consequences

### Positive

- CRUD rules are easy to locate: HTTP concerns in controllers, use-case rules in services, queries in repositories.
- The error contract is consistent across endpoints and safe to consume from clients.
- Constraints in both the service layer and the database give friendly errors in normal use and integrity under concurrent writes.
- Integration tests exercise the real EF Core model, migrations and PostgreSQL behavior, including cascades and enum serialization.

### Negative

- Services load and mutate tracked entities, which is simple for CRUD but shares read and write repository methods; paginated read paths will need dedicated query methods.
- Each new state-dependent rule requires a repository check plus a constraint that matches it; both must stay in sync.
- Project name uniqueness is case-sensitive, matching PostgreSQL's default equality. Case-insensitive uniqueness would need `citext` or a functional index.
- Automatic migrations in Development are convenient locally but not a production rollout strategy; production needs an explicit migration step and backup policy.
