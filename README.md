# ERP101 Backend (.NET 10)

Clean Architecture + CQRS (Mediator) + PostgreSQL + Redis. Design reference: `docs/architecture/SYSTEM-DESIGN.md` in the frontend repo (`../erp101`).

## Layers

```
Erp101.Api  ──►  Erp101.Infrastructure  ──►  Erp101.Application  ──►  Erp101.Domain
(HTTP)           (PostgreSQL, Redis)          (commands / queries)      (entities, rules)
```

Dependencies only point inward. `tests/Erp101.ArchitectureTests` fails the build if a layer breaks this.

| Project | Contains | Must not reference |
|---|---|---|
| `Erp101.Domain` | `Entity`, `AuditableEntity`, `IDomainEvent`, `Result` / `Error`, and later the business rules (purchase stages, FIFO, BOM tree) | anything (no Mediator, no EF Core) |
| `Erp101.Application` | CQRS contracts (`ICommand`, `IQuery`, handlers), pipeline behaviors, abstractions (`IUnitOfWork`, `ICacheService`, `IUserContext`, `IDomainEventHandler`), paging | Infrastructure, Api, Npgsql, ASP.NET Core |
| `Erp101.Infrastructure` | `ApplicationDbContext` (EF Core + Npgsql, snake_case, schema per module), audit and domain event interceptors, Redis cache, user context, health checks | Api |
| `Erp101.Api` | Minimal API endpoints (`IEndpoint`, discovered automatically under `/api/v1`), `Result` → ProblemDetails, global exception handler, Serilog, OpenAPI, `/health` | — |

## CQRS with Mediator

- **Library:** [`Mediator`](https://github.com/martinothamar/Mediator) (source generated, MIT). Handlers are registered at compile time, so there is no reflection on the hot path. We don't use MediatR because it requires a commercial license from v13.
- **Commands** change state and return `Result` or `Result<T>`. **Queries** never change state.
- **Business errors** are returned as `Result` failures (`Error.NotFound`, `Error.Conflict`…), which map to 404, 409, 422… **Exceptions** are only for unexpected failures.
- **Pipeline:** `LoggingBehavior` → `ValidationBehavior` (FluentValidation → 400) → `QueryCachingBehavior` (Redis, only for `ICachedQuery`) → handler.
- **Domain events** are raised by entities and dispatched **after** the transaction commits, to `IDomainEventHandler<T>` (cache invalidation, SignalR notifications).

### Adding a use case (convention)

```
Erp101.Application/Features/<Module>/<UseCase>/
    CreateProjectCommand.cs          sealed record : ICommand<Guid>
    CreateProjectCommandValidator.cs AbstractValidator<CreateProjectCommand>
    CreateProjectCommandHandler.cs   sealed class : ICommandHandler<CreateProjectCommand, Guid>
Erp101.Infrastructure/Persistence/Configurations/<Module>/ProjectConfiguration.cs   (ToTable("projects", Schemas.Organization))
Erp101.Api/Endpoints/<Module>/CreateProject.cs                                         sealed class : IEndpoint
```

Modules (one PostgreSQL schema each, see `Schemas.cs`): `org`, `bom`, `production`, `procurement`, `inventory`, `people`, `custom`.

How parts are delivered (fixed phases, one part at a time): [`docs/MODULE-PIPELINE.md`](docs/MODULE-PIPELINE.md). Each part's spec is in `docs/modules/`, its request examples in `docs/http/`.

## Shared rules every part gets for free

- **Audit:** every insert/update/delete of an `IAuditable` entity writes a row to `public.audit_log` (before/after as `jsonb`, user, time) in the same transaction (`AuditLogInterceptor`). Mark secrets with `.ExcludeFromAudit()` in the entity configuration.
- **Optimistic concurrency:** `Entity.Version` is PostgreSQL `xmin`. Single-record reads send `ETag` (`response.SetETag(version)`); updates and deletes read `If-Match` (`request.ReadIfMatch(out problem)`) and the handler checks `entity.HasVersion(expected)`, returning `Error.StaleVersion` (412). Missing `If-Match` → 428. A lost race between read and save also becomes 412.
- **Errors:** every error is `application/problem+json` with an Arabic `title` (`ProblemDetailsSetup`), an Arabic `detail`, a stable `code` and a `traceId`. FluentValidation's default messages are Arabic; field keys are camelCase.
- **Docs:** `/docs` (Scalar) over `/openapi/v1.json`, enabled by `OpenApi:Enabled`. Give each part's endpoints a tag (`.WithTags("…")`) so they appear as their own group.

## Running locally

```bash
docker compose up -d --build              # PostgreSQL 17, Redis 7, Seq (http://localhost:5341) and the API on http://localhost:8080
dotnet run --project src/Erp101.Api       # or run the API from source: http://localhost:5150 (needs `docker compose up -d postgres redis seq`)
dotnet test                               # unit, architecture and integration tests (integration tests need Docker running)
```

`/health` · `/docs` · `/openapi/v1.json`. In Development the API applies pending migrations at startup (`Database:MigrateOnStartup`).

Adding a migration after changing entities (`MigrationTests` fails if you forget):

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add <Name> -p src/Erp101.Infrastructure -s src/Erp101.Api -o Persistence/Migrations
```

## Tests

| Project | What | Needs |
|---|---|---|
| `Erp101.Domain.UnitTests` | entity rules, one folder per part | nothing |
| `Erp101.ArchitectureTests` | layer dependency rules | nothing |
| `Erp101.IntegrationTests` | the real API over PostgreSQL + Redis containers (Testcontainers); each part's acceptance scenarios | Docker |

## Build rules

- Everything targets `net10.0`, and **warnings are errors** (`Directory.Build.props`).
- Package versions live only in `Directory.Packages.props` (central package management).
- Connection strings: `appsettings.Development.json` holds the local docker-compose values. In production they come from environment variables (`ConnectionStrings__Database`, `ConnectionStrings__Cache`).
