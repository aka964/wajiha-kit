# The backend foundation, alone or with a frontend

`${CLAUDE_PLUGIN_ROOT}/starters/api/` is a verified project: ASP.NET Core on .NET 10, EF Core, PostgreSQL, sign-in with refresh tokens,
permissions, one reference entity (`suppliers`), the OpenAPI document and its drift test. Its `CLAUDE.md` is the authority on how it is
built and how an entity is added; this file only says how setup uses it. It serves the shapes the kit's frontends read, so nothing is
adapted between them.

| | api |
| --- | --- |
| `profile` in `wajiha-kit.json` | `api` |
| Needs | .NET 10 SDK (`dotnet --version` prints 10.x); Docker for the local database and the integration tests |
| `devPort` | 5080 (the database is on 5433) |
| Sign-in in development | `admin` or `viewer`, password `local-only` |
| Contract | `docs/api/openapi.json`, generated |

A user who names another backend stack, or already has a backend, does not get this foundation: section 2b of `SKILL.md`, or the OpenAPI link
of question 4.

## Folders

| The user wants | Where |
| --- | --- |
| Backend only | this folder is the project |
| Backend and a frontend | two projects side by side: `api/` and `web/`, each with its own `CLAUDE.md`, `.claude/` and git repository |

Two projects, not one: the kit's config, rules and gate belong to one stack each, and Claude Code loads them from the folder it is opened in.

## Before asking

- `dotnet --version`: no SDK, or older than 10: say so, name <https://dotnet.microsoft.com/download>, and stop the backend part. Never install it.
- `docker info`: not running is not a stop. Say that the API will not start and the integration tests will not run until it does.
- The folder is fit when it has none of `api/`, `web/` (both) or no `*.sln*`, `src/`, `tests/` (backend only).

## Build, in this order

1. **Copy** into the project folder (`mkdir -p api` first, for both). The command of `new-project-flow.md` with these excludes instead:
   `--exclude=bin --exclude=obj --exclude=TestResults --exclude=.vs --exclude=.git`.
2. **Rename:** `bash scripts/rename.sh <Name>`, the project's name in PascalCase (`ClinicBooking`). It changes the files, folders, namespaces and the local
   database's name, and deletes itself. Then `git init -b main` if agreed, `dotnet build <Name>.slnx`, `dotnet format <Name>.slnx`.
3. **Kit files**, from `templates/api/` (section 2b of `SKILL.md`, without its questions):
   - `.claude/rules/`: the nine rules of `templates/api/rules/`, and `git.md` and `scope.md` from `templates/shared/rules/`. The foundation's own `project.md` and
     `CLAUDE.md` stay. Delete `integrations.md` when the project calls no other service, and say so.
   - `.claude/settings.json` with `{{DEFAULT_BRANCH}}` `main`, `{{DEV_PORT}}` `5080`, no `sandbox.network.deniedDomains`.
   - `.claude/wajiha-kit.json` with `mode` `new`, `srcDirs` `["src","tests"]`, `sourceTypes` `["cs"]`, `devPort` `"5080"`,
     `stack` `{"packageManager":"dotnet","framework":"ASP.NET Core","runtime":"net10.0","data":"EF Core","tests":"xunit","format":"dotnet format"}`,
     `generatedPaths` `["**/bin/**","**/obj/**","docs/api/openapi.json"]`, and `commands`
     `{"typecheck":"dotnet build <Name>.slnx --nologo -v q","allTests":"dotnet test tests/<Name>.UnitTests --nologo -v q","formatFile":"dotnet format <Name>.slnx --include"}`.
     The gate runs the unit tests only: the integration tests need Docker, so they are run and reported by hand (`evidence.md`).
4. **The user's entities**, one at a time, by "Add an entity" of the project's `CLAUDE.md`: the ones the answer to question 2 names or implies, at most 8, fields
   from the answer. A state change, a limit or a relation the user did not state is a question or a line in the report, never a guess in the code.
   Permissions: the four per entity; `admin` has all, `viewer` reads.
5. **Remove the reference entity**, as the end of that section says, with `Migrations/` made again as one `Initial` (`dotnet tool restore`, then `dotnet ef migrations add`).
   `grep -rni supplier src tests` finds nothing.
6. **Green:** `dotnet build`, the unit tests, `docker compose up -d`, the integration tests with `UPDATE_OPENAPI=1`, then once more without it. No Docker: the integration tests
   and the OpenAPI file are "not checked" in the report, and the frontend waits for the file.
7. **Run:** `dotnet run --project src/<Name>.Api`, then `curl -s http://localhost:5080/health/ready` prints `Healthy`.

## Then the frontend, when there is one

`cd web` and follow `new-project-flow.md` from step 1. What differs:

- Question 4 is already answered: copy `../api/docs/api/openapi.json` to `docs/api/openapi.json`. The file has no `servers`; the address is `http://localhost:5080`.
- **Paths:** the API lives under `/v1`. Dashboard: every path of `src/constants/api.ts`, sign-in and `me` included (`v1/auth/login`, `/v1/me`). Fullstack: the paths stay, and
  the base URL ends in `/v1`.
- **Permissions:** the strings of `x-permissions`, as they are.
- **What the frontend asks for and this backend does not have.** Left alone, each one is a 404 and an error message on every page. For each: add the endpoint to the API first
  (its shape is in the frontend's types), or take the piece out of the frontend. Say in the summary which.

  | Frontend | Calls |
  | --- | --- |
  | dashboard, every page | `workspace` (the box above the menu), `notifications`, `search`, `directory` (user pickers) |
  | dashboard, its pages | `overview/*` (home), `audit-log` |
  | fullstack admin | `overview` (home), `profile` (settings) |

- **The env lines the user writes** (Claude cannot): dashboard `.env.development.local`: `VITE_USE_MOCK="false"`, `VITE_API_BASE_URL="http://localhost:5080"`,
  `VITE_AUTH_REFRESH="session"`. Fullstack `.env.local`: `VITE_ADMIN_API_MOCK=false`, `VITE_ADMIN_API_URL=http://localhost:5080/v1`, run with `npm run dev:api`.
  The API already allows `http://localhost:3000` and `http://localhost:5190`; another port goes in `Cors:Origins`.
- The website foundation signs nobody in and reads no API: beside it the backend is only useful when the site really reads something from it.
  Say so before building both.
- **Prove it together:** both running, sign in through the page, open one list, add a record, and see a taken code appear under its field.

## Report

The one of `new-project-flow.md`, plus: how to start both, the development users, what was not checked (Docker missing), the pieces of the frontend that were removed or got an
endpoint, and that Claude Code is opened in `api/` or in `web/`, not in the folder above them. A contract change starts in `api/`; its `openapi.json` is then copied to `web/`.
