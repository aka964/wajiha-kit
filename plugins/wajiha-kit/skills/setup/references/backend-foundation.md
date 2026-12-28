# The backend foundation, alone or with a frontend

`${CLAUDE_PLUGIN_ROOT}/starters/api/` is a verified project: ASP.NET Core on .NET 10, EF Core, PostgreSQL, sign-in with refresh tokens,
permissions, one reference entity (`suppliers`), the OpenAPI document and its drift test. Its `CLAUDE.md` is the authority on how it is
built and how an entity is added; this file only says how setup uses it. It serves the shapes the kit's frontends read, so nothing is
adapted between them.

| | api |
| --- | --- |
| `profile` in `wajiha-kit.json` | `api` |
| Needs | .NET 10 SDK (`dotnet --version` prints 10.x); Docker for the local database and the integration tests |
| Ports | its own for each project, from `kit-ports.sh` (step 2 of "Build"): API 52NN, database 55NN, web 30NN, browser tests 31NN. The foundation itself has 5080 and 5433 |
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

## With a frontend: one request, everything connected

The user asks once, says yes once, and then opens a browser and finds what they asked for. A finished API behind the untouched demo screens is
nothing to them. So for "both":

1. **Before the summary**, turn the whole answer to question 2 into numbered parts, a few entities each, in the order they depend on each other. Nothing the
   user named is left out: a part that cannot be built here (it needs an account or a contract of theirs) is said in the summary, with the reason.
   The yes to the summary covers every part. Do not ask again between parts, and do not stop to let the user look. It also covers, so say them in the summary
   and never ask later: connecting `web/` to the API on this machine, `git init` in both, the two `.gitignore` lines, `docker compose up` for the local database,
   the Playwright browser when none is cached, and starting both servers. An "ask" or "offer" in `new-project-flow.md` for one of these does not apply here.
   A detail the request leaves open: take the usual choice, write it down, and name it in the report. The only questions left are for something that the user alone has
   (an account, a contract) or that would delete or publish something; go on with the other parts meanwhile.
2. **After the yes**, write `PLAN.md` in the folder above `api/` and `web/`:

   ```text
   # Plan
   Status: building

   - [ ] 1. Sign-in and patients
   - [ ] 2. Appointments
   - later: /v1/portal/slots the user wants the client portal after the first month
   ```

   A part is ticked when it works in the browser, never when only its API is done. A `later:` line is for a path the user agreed to leave without a
   screen, never for one there was no time for.
3. **Copy and prepare both projects first** (steps 1 to 3 below, then steps 1 to 4 of `new-project-flow.md` in `web/`), and connect them:
   `"${CLAUDE_PLUGIN_ROOT}/scripts/kit-connect-api.sh" web`. Now, before any screen. It is the kit's own way to
   write these public localhost values, so the rule that Claude does not edit `.env*` does not stop it: run it without asking, and never hand it to the user. When it was
   not run, the Stop hook runs it.
4. **Then part by part, each one whole:** its entities in `api/` (steps 4 to 6), the new `openapi.json` copied to `web/docs/api/`, its screens in `web/` on the
   real API, tick it. Never start the next part in `api/` while this one has no screen. The demo pages go with the first part, the home page too.
   An operation that is not a plain create, edit or delete (approve, merge, upload, a PDF) needs its button too, on the screen where the work happens.
5. **The end is a check, not a feeling:** `"${CLAUDE_PLUGIN_ROOT}/scripts/kit-build-check.sh" .` compares every path of the API with what the frontend's code really uses, and
   prints `complete` or what is missing. Then start both and walk through each part in a browser as `admin` and as one other role. Only then change `Status: building` to `Status: done`
   and write the report. While it says `building`, the kit's Stop hook sends the session back to what is missing.

**A long build outlives a session.** `/wajiha-kit:setup` in a folder whose `PLAN.md` says `Status: building` asks nothing: run the check, say in one line how much is left, and go on.

## Build, in this order

1. **Copy** into the project folder (`mkdir -p api` first, for both). The command of `new-project-flow.md` with these excludes instead:
   `--exclude=bin --exclude=obj --exclude=TestResults --exclude=.vs --exclude=.git`.
2. **Rename:** `bash scripts/rename.sh <Name>`, the project's name in PascalCase (`ClinicBooking`). It changes the files, folders, namespaces and the local
   database's name, and deletes itself. **Ports**, once `web/` is copied too: `"${CLAUDE_PLUGIN_ROOT}/scripts/kit-ports.sh" .` from the folder that holds `api/` and `web/`
   (or the project folder, backend only). It prints the project's four ports and writes them in both projects: below, 5080 and 3000 mean those. Use them for `devPort` and
   `e2ePort` in both `wajiha-kit.json`, and in the report. Then `git init -b main` if agreed, `dotnet build <Name>.slnx`, `dotnet format <Name>.slnx`.
3. **Kit files**, from `templates/api/` (section 2b of `SKILL.md`, without its questions):
   - `.claude/rules/`: the nine rules of `templates/api/rules/`, and `git.md` and `scope.md` from `templates/shared/rules/`. The foundation's own `project.md` and
     `CLAUDE.md` stay. Delete `integrations.md` when the project calls no other service, and say so.
   - `.claude/settings.json` with `{{DEFAULT_BRANCH}}` `main`, `{{DEV_PORT}}` the API port, no `sandbox.network.deniedDomains`.
   - `.claude/wajiha-kit.json` with `mode` `new`, `srcDirs` `["src","tests"]`, `sourceTypes` `["cs"]`, `devPort` the API port as a string,
     `stack` `{"packageManager":"dotnet","framework":"ASP.NET Core","runtime":"net10.0","data":"EF Core","tests":"xunit","format":"dotnet format"}`,
     `generatedPaths` `["**/bin/**","**/obj/**","docs/api/openapi.json"]`, and `commands`
     `{"typecheck":"dotnet build <Name>.slnx --nologo -v q","allTests":"dotnet test tests/<Name>.UnitTests --nologo -v q","formatFile":"dotnet format <Name>.slnx --include"}`.
     The gate runs the unit tests only: the integration tests need Docker, so they are run and reported by hand (`evidence.md`).
4. **The user's entities** (with a frontend: those of the current part), one at a time, by "Add an entity" of the project's `CLAUDE.md`: the ones the answer to question 2 names or implies, fields
   from the answer. With a frontend of the kit there is no limit on their number: the parts of `PLAN.md` hold all of them. Backend only: at most 8 in the first build, the rest named in the report. A state change, a limit or a relation the user did not state is a question or a line in the report, never a guess in the code.
   Permissions: the four per entity; `admin` has all, `viewer` reads.
   **Time zone:** `TimeZone` in `src/<Name>.Api/appsettings.json` is `UTC` in the foundation. Set the IANA name of where the users are (`Asia/Baghdad`): this machine's zone unless the
   request says another place, and name it in the report. Every rule about a day uses `clock.Today()`, never the server's own date.
   **Users:** `/v1/users` is part of the foundation and stays: the first administrator adds the others there. The roles the user named replace `viewer` in `Roles` (and its `All`), in
   `UserFields.RolePattern`, in the dashboard's `src/constants/roles.ts` and in `shell.roles.*` of both languages (fullstack: `src/features/admin/constants/roles.ts` and
   `users/locales`).
5. **Remove the reference entity**, as the end of that section says, with `Migrations/` made again as one `Initial` (`dotnet tool restore`, then `dotnet ef migrations add`).
   `grep -rni supplier src tests` finds nothing.
6. **Green:** `dotnet build`, the unit tests, `docker compose up -d`, the integration tests with `UPDATE_OPENAPI=1`, then once more without it. No Docker: the integration tests
   and the OpenAPI file are "not checked" in the report, and the frontend waits for the file.
7. **Run:** `dotnet run --project src/<Name>.Api`, then `curl -s http://localhost:5080/health/ready` prints `Healthy`.

## Then the frontend, when there is one

`cd web` and follow `new-project-flow.md` from step 1. What differs:

- Question 4 is already answered: copy `../api/docs/api/openapi.json` to `docs/api/openapi.json`. The file has no `servers`; the address is the API port of `kit-ports.sh`.
- **Paths:** the API lives under `/v1`. Dashboard: every path of `src/constants/api.ts`, sign-in and `me` included (`v1/auth/login`, `/v1/me`). Fullstack: the paths stay, and
  the base URL ends in `/v1`.
- **Permissions:** the strings of `x-permissions`, as they are.
- **The dashboard's frame is served:** workspace, notifications, search, the people picker, the change log and the home page's numbers are in the API. Each entity of the
  user joins them by the lines that "Add an entity" of `api/CLAUDE.md` names; then add the same entity to the dashboard's search groups, notification targets, change-log
  names and home cards ("Show the entity in search, notifications and the home page" in its `CLAUDE.md`). An entity left out of one side is an empty group or an unknown name.
  Set `Workspace.Name` in `src/<Name>.Api/appsettings.json` to the project's name.
- **The fullstack admin has no such frame.** Those paths of the API stay without a screen (`kit-build-check.sh` knows), and its home page counts from the list of the main entity.
- **Two people, one record:** both reference features read the record again for its `ETag` and send `If-Match`. A copied feature keeps that.
- **The connection** is already made by `kit-connect-api.sh` (step 3 above): the dashboard's `npm run dev` and the fullstack's `npm run dev:api` talk to
  the API of `../api`, not to the mock. Section 5 of `openapi-to-entities.md` (env lines for the user) and its limit of 8 entities do not apply here.
  The API already allows the web port; any other goes in `Cors:Origins`. The mocks stay for the tests.
- The website foundation signs nobody in and reads no API: beside it the backend is only useful when the site really reads something from it.
  Say so before building both.
- **Users:** the screen and "change password" are in both: `src/features/dashboard/users/` and the account menu, or `src/features/admin/users/` and the settings page. Keep them.
- **Prove it together:** both running, sign in through the page, open one list, add a record, and see a taken code appear under its field.

## Files for a server

The copy brings `Dockerfile`, `compose.production.yaml`, `.env.example` and `.github/workflows/ci.yml`, already renamed. Setup deploys nothing and builds no image: say in the report that they are
there and that "Before a deployment" of `api/CLAUDE.md` says what to fill in. `.env` on the server is the user's to write.

## Report

The one of `new-project-flow.md`, plus: how to start both, the development users, what was not checked (Docker missing), the pieces of the frontend that were removed or got an
endpoint, and that Claude Code is opened in `api/` or in `web/` for later work, not in the folder above them. A contract change starts in `api/`; its `openapi.json` is then copied to `web/`.
