# ADR 0001: Package by layer in a single API project

- **Status:** Accepted
- **Date:** 2026-12-29

## Context

EasyScale needs a code organization that makes request flow and dependency direction obvious, supports a growing set of CRUD, authentication and pagination features, and keeps local development and deployment simple.

The domain is intentionally cohesive: workspaces contain projects, projects contain tasks, and most operations share the same database and request pipeline. Splitting the application into multiple deployable services or separate domain projects would add mapping and infrastructure overhead before there is a boundary that justifies it.

## Decision

The API lives in a single project, `EasyScale.Api`, organized by technical layer:

- `Controllers` receive HTTP requests and return HTTP responses.
- `Services` contain use-case orchestration and business rules.
- `Repositories` encapsulate data access and query construction.
- `Data` contains the EF Core `DbContext`, entity configurations and migrations.
- `Models`, `DTOs`, `Validators`, `Mappings` and `Common` hold supporting types.

Dependencies point inward through the layers:

```text
Controllers -> Services -> Repositories -> Data (DbContext)
     |             |             |
    DTOs       DTOs/Models      Models
```

Controllers do not access `AppDbContext` or repositories directly. Entities are never returned from HTTP endpoints; responses always use DTOs. Repositories are specific to their aggregate rather than built on a generic repository abstraction, and `AppDbContext` acts as the unit of work.

Test projects and benchmarks remain separate projects in the same solution so they can reference the API without being shipped with it.

## Consequences

### Positive

- Request flow is easy to follow and to explain in interviews and design reviews.
- A single deployable unit keeps Docker, migrations and local setup simple.
- Feature work can be introduced one layer at a time with small, reviewable commits.
- The structure leaves room to introduce CQRS-style read queries or vertical slices later without a full rewrite.

### Negative

- Technical layers can become large as the feature set grows; folders such as `Services/Implementations` need discipline to stay cohesive.
- Layer boundaries are enforced by convention and code review rather than by separate assemblies or a compiler.
- A future migration to Clean Architecture or vertical slices would require moving files and updating namespaces; that trade-off should be evaluated in a new ADR when the codebase justifies it.
