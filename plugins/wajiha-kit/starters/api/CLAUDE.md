# CLAUDE.md: Starter API

An ASP.NET Core API on .NET 10 with EF Core and PostgreSQL. `suppliers` is the reference entity: a new entity copies its
files, then it is deleted.

Area rules are in `.claude/rules/` (they load when a matching file is read or edited). This file says where things are and
how to add one; the rules say why. Project facts: `.claude/rules/project.md`.

## Hard rules

- Never invent a business rule, a state transition or a contract change. When the requirement and the code cannot
  establish it, stop and ask.
- A published contract (routes, fields, status codes, error codes, paging, permissions) changes only when the task says so.
- Every change in HTTP behaviour regenerates `docs/api/openapi.json` in the same change. Never edit that file by hand.
- An endpoint binds, calls one use case, maps the answer. No rule and no query in a controller.
- Closed by default: an endpoint declares its permission, or `[AllowAnonymous]` with a reason.
- The caller comes from the verified token (`User.Id()`), never from the request.
- A rule about a day asks `clock.Today()` (the `TimeZone` setting), never `DateTime.Now` or the date of `GetUtcNow()`.
- Whatever starts, continues or ends a session, or changes a user's access, runs in `InTransactionAsync` and takes `IUserRepository.LockAsync` first.
- No secret in source or committed config. `appsettings.Development.json` holds values for this machine's containers only.
- An applied migration is never edited or removed; a new one corrects it.
- Never say a build or a test passed unless it ran in this session: give the command and the result.
- Ask before every commit and push. Never open or merge a PR, never push to `main` or `master`.

## Commands

```sh
docker compose up -d                                   # the local database, on port 5433
dotnet run --project src/Starter.Api                   # http://localhost:5080, migrates and seeds in Development
dotnet build Starter.slnx                              # warnings are errors
dotnet test tests/Starter.UnitTests                    # no database: rules, layers, messages (the gate runs this)
dotnet test tests/Starter.IntegrationTests             # the real API on PostgreSQL; Docker must be running
dotnet format Starter.slnx --verify-no-changes
UPDATE_OPENAPI=1 dotnet test tests/Starter.IntegrationTests --filter OpenApiTests     # writes docs/api/openapi.json
dotnet tool restore                                    # once, for dotnet ef
dotnet ef migrations add <Name> --project src/Starter.Infrastructure --startup-project src/Starter.Api --output-dir Persistence/Migrations
```

PowerShell sets the variable first: `$env:UPDATE_OPENAPI=1; dotnet test ...; $env:UPDATE_OPENAPI=$null`.
Without Docker for the tests: `TEST_POSTGRES="Host=...;Username=...;Password=..."`, a server whose user may create databases.
Each run makes its own database and drops it. Never point it at a live server.

Development signs in as `admin` or `viewer`, password `local-only`.

## Where things are

```text
src/Starter.Domain/          entities, value objects, ErrorCodes, DomainException. References nothing.
src/Starter.Application/     one class per use case (CreateSupplier), the interfaces it needs, Permissions and Roles
src/Starter.Infrastructure/  Persistence/ (DbContext, configurations, repositories, queries, Migrations/), Auth/
src/Starter.Api/             <Entity>/ (controller, models), Auth/, Http/ (errors, paging, language, limits), OpenApi/
tests/Starter.UnitTests/     domain rules, LayerTests (who may reference whom), MessagesTests (every code has a text)
tests/Starter.IntegrationTests/   the contract, read as raw JSON, on a real PostgreSQL
docs/api/openapi.json        the contract the frontend is built from
```

- **Writes** load the entity, call its operation and save through `IUnitOfWork`. **Reads** go from `I<Entity>Queries`
  straight to a view record.
- **Refusals** are `DomainException(kind, code, field)`, thrown where the rule lives. `ApiProblems` turns the kind into a status and the
  code into a sentence. Nothing else builds an error body.
- **Uniqueness and who-saved-first** are decided by the database; `AppDbContext` turns its refusal into a `DomainException`. Never
  check first and save later.
- **Texts a user reads** are in `src/Starter.Api/Http/Messages.resx` (English) and `Messages.ar.resx`, by code.
- **Users** (`Users/`) are part of every project, not an example: an administrator adds, stops and resets them. Nobody changes their own role or
  state, so one active administrator always remains. Roles are code: `Roles`, `UserFields.RolePattern`, and the dashboard's `roles.ts`.
- **What a person types** carries `TypedText.OneLine` or `TypedText.Lines` on the model: PostgreSQL cannot store every character.
- **The dashboard's frame** (`Shell/`): change log, home page, search, people picker, notifications, workspace. They know records by `RecordTypes`, never by class.
- **Versions:** `ETag` on a record, `If-Match` on its change, 412 when it is old (`EntityTags`).

## Add an entity

Copy each `Supplier*` file of the reference entity and rename it. In this order, building after each step:

1. **Domain:** `<Entities>/<Entity>.cs`, an `IRecord` (what the change log and the bell call it), and its details record with the length limits; its codes in `ErrorCodes`. Operations are named for
   what happens (`Deactivate`), not `Update`.
2. **Application:** the use cases, `I<Entity>Repository`, `I<Entity>Queries` with the view and the filter; four permissions in
   `Permissions` (and in `All`), given to roles in `Roles`; one line per use case in `DependencyInjection`; its line in `RecordTypes`.
3. **Infrastructure:** the configuration (lengths from the domain, a unique index with a named constant, an index per sortable column), the
   repository, the queries; its line in `ChangeLog.ByClass` (with the fields to hide) and in `RecordSources.ByType`; a `DbSet` and, for a unique index, a `catch` in `AppDbContext`; both registered in
   `DependencyInjection`. Then the migration: read its up and its down.
4. **Api:** the models (limits from the domain, an `<example>` on each property) and the controller (`Name` is the
   operationId, `[Authorize(Policy = ...)]`, one `[FailsWith]` per refusal); the messages in both languages; its property in `SearchResponse`, and in
   `OverviewSummaryResponse` when it is counted on the home page.
5. **Tests:** copy `SupplierTests` in both test projects. Keep the cases for bad input, a taken code, an old version, an unknown id, a
   viewer, and the page edges.
6. Regenerate `docs/api/openapi.json`, read the diff, run both test projects.

**What these lines give for free:** every save of an `IRecord` is written to the change log (who, when, old and new value) in the same transaction, the record is
found by search, counted and listed on the home page, each only for who may read it. A record without them stops the save, so none is forgotten.

**The bell:** a use case tells people with `INotifier.Notify(user, ...)` or `NotifyHoldersAsync(permission, ...)`, from a kind in `Notices`; its texts are
`NOTICE_<KIND>` and `NOTICE_<KIND>_TEXT` in both languages. Tell someone only what they would act on.

A record that belongs to one user or tenant also filters by its owner inside the repository and the queries, and gets a test for
"another user's record". The starter has no such record and no tenants.

Delete the reference entity when the first real one is done. First point the shared tests at the new entity (`LayerTests`, `HttpTests` and
`AuthTests` name suppliers) and this file's examples too. Then delete every `Supplier*` file, its lines in the files named above, `DemoSuppliers` in
`DatabaseSetup`, a new migration that drops the table (before the first deploy: delete `Migrations/` and add `Initial` again), then
`grep -rni supplier src tests` must find nothing.

## With a frontend

- The kit's frontends read these shapes as they are. The API's base path is `/v1`.
- The frontend's origin goes in `Cors:Origins`. With `Auth:RefreshTokenInCookie` true, the dashboard sets
  `VITE_AUTH_REFRESH="cookie"`: the refresh token is then out of any script's reach. Prefer it in production; the two must
  share a site (`app.example.com` and `api.example.com` do).
- The site-and-admin foundation does the same with `VITE_ADMIN_AUTH_REFRESH=cookie`.
- Both send `If-Match` with every edit, so a record someone else changed meanwhile is refused (412), not overwritten.
- `Workspace` in `appsettings.json` is the name in the box above the dashboard's menu.

## Before a deployment

`.env.example` lists every setting of a server; the real values are environment variables there, never in a committed file. Without
`Auth__SigningKey` (at least 32 random characters) the API does not start.

- **One server:** `compose.production.yaml` runs the database, the migrations and the API, for a proxy on the same machine that holds the certificate.
- **Another host:** the `Dockerfile`, and `migrate` as its argument once per version, before the new version starts
  (`dotnet Starter.Api.dll migrate`; two at the same time wait for each other). A migration must leave the running version working: add first, remove one release later.
- **`Proxy__Networks__0`:** where the proxy calls from (`10.0.0.0/8`). Left empty behind a proxy, all visitors share one sign-in limit, and the
  API says so in its log. Never a network that visitors can call from.
- **The first administrator** comes from `Database__FirstAdminUsername` and `...Password` while there is no user, and adds the others at `/v1/users`.
- `/health/live` and `/health/ready` are for the host's checks. The OpenAPI document is served in Development only.
- `.github/workflows/ci.yml` builds, checks the format, runs both test projects on PostgreSQL and builds the image. It deploys nothing.
