# Itqan Backend — إتقان: منصة تخطيط التصنيع (.NET 10)

**From product tree to finished product.** REST API for **Itqan**, a manufacturing planning platform.

> **A Raad product, open source.** Itqan is developed for **Raad** and published under the MIT license. Built by [Ahmad Jarad](https://github.com/Ahmadjarad47).

> Front end: [`itqan-web`](https://github.com/Ahmadjarad47/itqan-web) (Angular 22). The code keeps its original `Erp101.*` project names.

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white) ![PostgreSQL](https://img.shields.io/badge/PostgreSQL-4169E1?logo=postgresql&logoColor=white) ![Redis](https://img.shields.io/badge/Redis-DC382D?logo=redis&logoColor=white) ![License: MIT](https://img.shields.io/badge/license-MIT-green)

## The idea

A manufacturer building a complex product has to answer the same questions for thousands of parts: *what is it made of, what does it cost, do we make it or buy it, who supplies it, when is it produced, and is it in stock?* Usually those answers sit in separate spreadsheets that never agree.

**Itqan** (إتقان, "mastery and precision in craft") connects them all through the **product tree (BOM)**: engineering → live cost roll-up → MAKE/BUY decision (MCDM) → a 10-stage purchasing workflow with RFQs and supplier comparison → production routing and scheduling → warehouses with FIFO costing → tasks, roles and custom fields.

**Modules:** organization & people · programs & projects · BOM · production · warehouses & requisitions · procurement (suppliers, purchase requests, quotes, MCDM, warehouse receipt) · tasks & chat · custom fields. Each one is delivered spec → domain → storage → application → API ([pipeline](docs/MODULE-PIPELINE.md)).

## Architecture

Clean Architecture + CQRS (Mediator) + PostgreSQL + Redis.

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

Every operation is a folder, split into `Commands` and `Queries`, **one type per file**. The API mirrors it with one endpoint per folder. Part 01 is the reference (`Features/People/Roles`):

```
Erp101.Application/Features/<Module>/<Resource>/
├── Commands/
│   └── CreateRole/
│       ├── CreateRoleCommand.cs            sealed record : ICommand<RoleResponse>
│       ├── CreateRoleCommandValidator.cs   AbstractValidator<CreateRoleCommand>    (only when there are fields)
│       └── CreateRoleCommandHandler.cs     sealed class : ICommandHandler<…>
├── Queries/
│   └── GetRoles/
│       ├── GetRolesQuery.cs                sealed record : IQuery<…>
│       ├── GetRolesQueryHandler.cs
│       └── RoleListItem.cs                 response used only by this query
└── Common/                                 shared by several operations of the resource
    ├── RoleResponse.cs
    ├── RoleMapping.cs                      ToResponse()
    └── RoleRules.cs                        FluentValidation rules reused by validators

Erp101.Api/Endpoints/<Module>/<Resource>/<Operation>/
    CreateRoleEndpoint.cs                   sealed class : IEndpoint — route, permission, tag; only sends to Mediator
    CreateRoleRequest.cs                    request body (when there is one)

Erp101.Domain/<Module>/                     Role.cs, RoleErrors.cs (Arabic business errors), Permissions.cs
Erp101.Infrastructure/Persistence/Configurations/<Module>/RoleConfiguration.cs   ToTable("roles", Schemas.People)
```

Names: `<Operation>Command` / `<Operation>Query` / `<Operation>Endpoint`, and the folder is `<Operation>` (`CreateRole`, `GetRoleById`). Queries are named `Get…`.
Handlers read and write through `IApplicationDbContext` (each part adds its `DbSet`s) and commit with `IUnitOfWork`.

`tests/Erp101.ArchitectureTests/FeatureStructureTests.cs` fails the build when a command or query is outside its folder, a handler or validator is not next to its message, an endpoint is not in its own operation folder, or a file under `Features/` or `Endpoints/` declares more than one type.

Modules (one PostgreSQL schema each, see `Schemas.cs`): `org`, `bom`, `production`, `procurement`, `inventory`, `people`, `custom`.

How parts are delivered (fixed phases, one part at a time): [`docs/MODULE-PIPELINE.md`](docs/MODULE-PIPELINE.md). Each part's spec is in `docs/modules/`, its request examples in `docs/http/`.

## Shared rules every part gets for free

- **Audit:** every insert/update/delete of an `IAuditable` entity writes a row to `public.audit_log` (before/after as `jsonb`, user, time) in the same transaction (`AuditLogInterceptor`). Mark secrets with `.ExcludeFromAudit()` in the entity configuration.
- **Optimistic concurrency:** `Entity.Version` is PostgreSQL `xmin`. Single-record reads send `ETag` (`response.SetETag(version)`); updates and deletes read `If-Match` (`request.ReadIfMatch(out problem)`) and the handler checks `entity.HasVersion(expected)`, returning `Error.StaleVersion` (412). Missing `If-Match` → 428. A lost race between read and save also becomes 412.
- **Errors:** every error is `application/problem+json` with an Arabic `title` (`ProblemDetailsSetup`), an Arabic `detail`, a stable `code` and a `traceId`. FluentValidation's default messages are Arabic; field keys are camelCase.
- **Docs:** `/docs` (Scalar) over `/openapi/v1.json`, enabled by `OpenApi:Enabled`. Give each part's endpoints a tag (`.WithTags("…")`) so they appear as their own group.
- **Authentication:** everything under `/api/v1` requires `Authorization: Bearer <accessToken>` (from `POST /api/v1/auth/login`) unless the endpoint says `.AllowAnonymous()`. The employee is the ASP.NET Core Identity user. Access tokens (15 min) carry identity only; permissions come from Redis (`perm:{employeeId}`) and are cleared on every change, so they apply on the next request. Refresh tokens (7 days) live in an HttpOnly cookie and rotate on every use.
- **Permissions:** an endpoint names one of the 20 keys in `Domain/People/Permissions.cs` as its policy: `.RequireAuthorization(Permissions.AdminUsers)`. No policy registration needed.
- **Enums** are kebab-case text everywhere: JSON (`JsonStringEnumConverter` with `KebabCaseLower`, in `Program.cs`), the database (`.HasConversion<KebabCaseEnumConverter<T>>()` plus a CHECK constraint from `KebabCaseEnumConverter<T>.AllTexts`) and query strings (`KebabCaseEnum.ParseQuery<T>`, because minimal APIs bind query enums with `Enum.TryParse`).
- **Ids** are UUIDv7 made by the domain (`ValueGeneratedNever`), so a new child added to a loaded collection is inserted, not updated.
- **Aggregates with children** (a model and its serial units): children have no ETag of their own; every child change goes through the root and bumps a revision column on it, so the root's `xmin` (ETag) changes too.
- **Trees** (the product tree): each node is its own record with its own ETag (not one aggregate), so edits to different components never conflict. Handlers load one project's nodes in a single query and use `Domain/Bom/BomTree` for levels, paths and quantities; levels are never stored. Deletes remove the subtree node by node so each row reaches `audit_log`.
- **Unique codes:** handlers check first and return a named 409; a race that slips past becomes `409 Conflict.Duplicate` (`GlobalExceptionHandler`).

## Configuration

| Key | Development | Production |
|---|---|---|
| `ConnectionStrings:Database` / `:Cache` | docker-compose values (PostgreSQL on host port **55432**) | environment variables |
| `Jwt:SigningKey` | dev key in `appsettings.Development.json` | `Jwt__SigningKey`, at least 32 characters (startup fails otherwise) |
| `Seed:AdminEmail` / `Seed:AdminPassword` | `admin@factory.example` / `Admin12345` | required on first start; the administrator must change the password at first sign-in |
| `Seed:Demo` / `Seed:DemoPassword` | `true` / `Demo12345` (11 departments, 13 employees: `u-pm`, `u-eng`, `u-buyer`, `u-store`, `e-1`…`e-9` `@factory.example`) | `false` |
| `RateLimiting:AuthPerMinute` | 10 | 10 |

## Running locally

```bash
docker compose up -d --build              # PostgreSQL 17, Redis 7, Seq (http://localhost:5341) and the API on http://localhost:8080
dotnet run --project src/Erp101.Api       # or run the API from source: http://localhost:5150 (needs `docker compose up -d postgres redis seq`)
dotnet test                               # unit, architecture and integration tests (integration tests need Docker running)
```

`/health` · `/docs` · `/openapi/v1.json`. In Development the API applies pending migrations at startup (`Database:MigrateOnStartup`).

**Deploying to a server:** `docker-compose.prod.yml` (Caddy with automatic HTTPS → API → PostgreSQL, Redis, Seq; secrets from `.env`, see `.env.example`). Step by step for Ubuntu: [`docs/DEPLOYMENT.md`](docs/DEPLOYMENT.md). Behind a proxy set `ForwardedHeaders:Enabled` so the per-IP rate limit sees the real client address.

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
