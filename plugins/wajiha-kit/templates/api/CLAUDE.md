# CLAUDE.md — {{PROJECT_NAME}}

{{PROJECT_DESCRIPTION}}

A backend project. The kit adapts to the stack the project really uses, recorded in
`.claude/wajiha-kit.json` (`stack`, `commands`, `srcDirs`, `sourceTypes`). Read it before assuming a tool.

Stack: {{FRAMEWORK}} on {{RUNTIME}} · data {{DATA_LIB}} · tests {{TEST_RUNNER}}. Source folders: `{{SRC_DIR}}`.

Area rules: `.claude/rules/` (loaded on read or edit of a matching file, not on search). `layers.md` says where each
kind of code lives; `evidence.md` says when a task is done. Project facts the rules refer to (the error style, the
existing error and paging shape, soft or hard delete, how migrations are written, where requirements live) are in
`project.md`: read it first, and fill a line the first time its fact is decided.

## Hard rules

- Follow the stack above and the project's own layering. Do not add a second library for something the project
  already has one for (a second ORM, mediator, validation or mapping library).
- Never invent a business rule, a state transition or a contract change. When the requirement and the code cannot
  establish it, stop and ask.
- A published contract (routes, fields, status codes, error codes, paging, permissions, events) changes only when the
  task says so. A change in HTTP behaviour and its OpenAPI ship together (`openapi.md`).
- An entry point binds, calls one use case and maps the result. No business rule, no query in it (`layers.md`).
- The server enforces access on this record for this caller. The caller's identity and tenant come from the verified
  token, never from the request (`api-security.md`).
- Every query is parameterized. No secret, key, token or connection string in source, committed config or a log.
- A migration that has been applied anywhere is never edited or removed; a new one corrects it (`data.md`).
- Never claim a build, a test or a check passed unless it ran in this session: give the command and the result.
- Never run against the live host or a live database ({{LIVE_HOST}}). Use a local or test database, or UAT ({{UAT_HOST}}).
- Never touch deploy config (`.github/`, `deploy/`), production settings or generated files (`bin/`, `obj/`).
- One branch per task from `origin/{{DEFAULT_BRANCH}}`. Ask before every commit and push. Never open or
  merge a PR, never push to {{PROTECTED_BRANCHES}}.

## Commands

The real commands are in `.claude/wajiha-kit.json` (`commands`). The gate runs the first two when the work stops.

```sh
{{TYPECHECK_CMD}}          # the build: the gate's first check
{{ALL_TESTS_CMD}}          # the whole test suite: the gate's second check
{{MIGRATION_CHECK_CMD}}    # no pending model change; run it after a model or migration change
```

The gate does not run what needs something started first (a container runtime, a database), the OpenAPI drift check
or the migration check: run those when the change touches them and report each result (`evidence.md`).

## Folder layout

The project's own: "Where things are" in `.claude/rules/project.md`. How responsibilities are split is fixed
(`layers.md`: entry point, use case, domain, infrastructure, dependencies pointing inward); folder, project and file
names follow the project.

## Task delivery

- A non-trivial change (an endpoint or its contract, a migration, messaging, access or personal data, more than one
  layer) gets a short plan first and waits for a yes. A trivial one is done directly.
- A larger piece can go to the `backend-dev` agent, its tests to `test-engineer`, and a change to access, sessions or personal data to
  `backend-security-reviewer`.
- Implement with `task` for a new task and `verify` before saying done. The gate asks `backend-reviewer` for a review
  when the checks pass; every blocker is fixed inside the plan.
- The report carries the requirements table of `evidence.md` for a non-trivial change, and stays short for a trivial one.
- Long runs: keep a todo list and keep going until done or truly blocked.

## With a frontend

- The contract both sides read is `docs/api/openapi.json`, generated from the code, never typed by hand (`openapi.md`).
- In one repository a change to an endpoint also updates what the frontend took from the spec. In separate
  repositories the report lists each changed operation, marked breaking or safe.
- A request from the frontend (`docs/backend-requests.md`) is answered in the spec first, then in code.

## Branches and environments

- Task branches come from `origin/{{DEFAULT_BRANCH}}`; the user opens PRs from
  `https://github.com/{{GITHUB_REPO}}/compare/{{DEFAULT_BRANCH}}...<branch>?expand=1`.
- Conventional commits (`fix(orders): …`), never `--no-verify`.
- The API runs locally on :{{DEV_PORT}}.

## How the user talks (short, mixed languages, typos: read intent, not spelling)

| They write                        | They mean                                                       |
| --------------------------------- | --------------------------------------------------------------- |
| `commit`, `commit push`, `yes`    | Approval to commit **and** push the task branch (`commit-push`) |
| `continue`                        | Resume the last unfinished step; don't restart or re-ask        |
| `all`, `check all`                | Every occurrence, proven by a final grep                        |
| `link`, `link pr`                 | Print the compare link + PR description (`commit-push`)         |
| `why …?`, `explain`               | Answer only, no edits                                           |

## Conventions

- Comments explain why, never what. No commented-out code, no dead branch, no TODO left behind.
- Code, comments, identifiers and commits in English; talk to the user in their language.
- Behaviour with logic or branching gets a test on what a caller can observe; a DTO or generated code does not.
