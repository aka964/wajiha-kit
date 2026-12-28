# Changelog

Versions are the `version` in `plugins/wajiha-kit/.claude-plugin/plugin.json`. A project only receives an update when
that number changes.

## 1.25.0
What was left before the kit can carry a real project from the first request to a server.

- **The API foundation serves everything the dashboard's frame asks for:** the change log, the home page, search, the people picker, notifications and the workspace. Every save of a
  record is logged in the same transaction, and each person sees only the kinds of record they may read. The edit dialogs have a "Change log" button.
- **Two people editing one record.** Both frontends send the version they read; the second save is refused, the newer record is shown, and what was typed stays.
- **Site and admin:** the admin renews its session instead of signing out after 15 minutes, and has a users screen and "change password". Its home page no longer needs an endpoint
  of its own. A session saved by an older version signs in again once.
- **To a server:** `Dockerfile`, `compose.production.yaml`, `.env.example`, a CI workflow, and `migrate` as a command of the API. `Proxy:Networks` names the proxy, so
  the sign-in limit counts visitors, not the proxy. A missing setting stops the start before the database is touched.
- **Agents and skills for a backend:** `backend-dev` and `backend-security-reviewer`; `dev`, `verify`, `review`, `refactor` and `task` know a backend project.
- `check:bundle` of the site-and-admin foundation accepts the URL parser of any list page, not only the one of suppliers.
- The tests compare the foundations: every path a frontend asks for is in the API's document, and the other way round.
- Projects made earlier do not change: these are files of the foundations.
- Not run yet: the image build, the CI workflow, and a whole setup session with this version.

## 1.24.0
What the first finished project (a small lending library) still lacked before a real server.

- **Users.** The API foundation has `/v1/users` (list, add, change role or state, reset the password) and the dashboard its screen, with "change password" in the account menu. The first
  administrator adds the others; nobody changes their own access, and an administrator who lost the role cannot use the token still in hand to make another one.
- **A changed password leaves no session behind.** Sign-in, refresh, password change and access change take one lock on the user, so none passes another. Tested with requests at the same moment.
- **"Today" is the day of the users**, from the new `TimeZone` setting, not of the server. The API does not start with an unknown zone.
- **Each project gets its own local ports** (`kit-ports.sh`), so two can run at once. `kit-connect-api.sh` reads the API's port from the project.
- Text with a character that PostgreSQL cannot store is a 400 with the field, not a 500.
- Projects made earlier do not change: these are files of the foundations.

## 1.23.1
- **Two projects of the kit no longer share one Docker project.** Both had their database in a folder named `api`, so starting the second one replaced the first one's
  container (its data stayed). `compose.yaml` now has a name, which `rename.sh` sets. A project made before this keeps its old name: adding one later would start an empty database.

## 1.23.0
The first real run with 1.22.0 finished every part, its API and its screens, and then stopped to ask for a yes to the last step: the frontend was still on mock data.

- **The connection is never a question.** The Stop hook makes it when setup did not, then sends the session back to look at each part in the browser on the real API.
- **One yes covers the whole build of a backend with its frontend**: the connection, `git init`, the local database, the test browser, both servers. Setup says so in the summary.
- **`kit-build-check.sh` also names a path that is written in the list of paths but that no code uses**, and a fullstack project whose admin is not connected.
- `kit-connect-api.sh` no longer needs a second file beside the env file.

## 1.22.1
- **`kit-build-check.sh` no longer reports a path that a helper builds.** With `byId('/v1/labs')` in `api.ts`, it said that no screen uses `/v1/labs/{id}`.

## 1.22.0
One request now ends in a working product. In the first real run with "build the backend too", the session built most of a large API and stopped; the
frontend was still the untouched demo on mock data.

- **Backend and screens are built together, part by part, without more questions.** Setup turns the whole request into parts (`PLAN.md`), and a part is
  finished when it works in the browser, not when its API is done.
- **A Stop hook (`build-gate.sh`) sends the session back while something is missing**, as long as each stretch leaves less to do. It works only where `PLAN.md` says
  `Status: building`.
- **`kit-build-check.sh` decides what is missing**: every path of the API's OpenAPI document that no screen calls, demo pages, mock data, unfinished parts.
- **`kit-connect-api.sh` connects the frontend to the local API.** The user no longer writes an env file by hand for it.
- `/wajiha-kit:setup` in a folder with an unfinished `PLAN.md` goes on where it stopped.
- The settings the kit writes, and the README, name this repository as the marketplace.
- Not run yet: a whole setup session with this flow.

## 1.21.1
- **The backend foundation builds on a machine with more than one NuGet feed.** Central package versions with two feeds is `NU1507`, and warnings are
  errors, so the restore stopped. The project now has its own `nuget.config` (nuget.org only). A vulnerability warning
  (`NU1901` to `NU1904`) no longer stops the build; it is still shown.
- **Its OpenAPI document is the same on Windows and Linux.** A description of several lines carried the line ending of the machine that built it, so
  the drift test failed on Windows.
- Checked on Windows with Docker Desktop: the 79 integration tests on a PostgreSQL 17 container.

## 1.21.0
A backend foundation, so setup can build the backend, the frontend, or both.

- **`starters/api`**: ASP.NET Core on .NET 10, EF Core, PostgreSQL, in four layers with a test that keeps them apart. Sign-in, rotating
  refresh tokens (in the body or in an HttpOnly cookie), permissions by role, `suppliers` as the reference entity, one error body with a
  stable `code` and messages in Arabic and English, `ETag` and `If-Match`, and `docs/api/openapi.json` generated from the code
  with a test that fails when the two differ. `scripts/rename.sh` gives it the project's name.
- **Setup asks "should I build the backend too?"** when there is no OpenAPI link, and offers a backend alone. With a frontend the result is two
  projects, `api/` and `web/`, and the frontend is built from the backend's own document (`references/backend-foundation.md`).
- **The fullstack foundation builds again.** Two files its code imports had never been committed (`features/site/i18n/page-text.ts`,
  `features/site/layout/use-idle-prefetch.ts`), so a fresh copy failed its typecheck. They follow the website foundation's.
- **The fullstack admin uses the same names as the dashboard:** the status filter is sent as `isActive=true|false` (it was `status=active`), and the
  permissions are `supplier:create` and `supplier:update` (they were one `supplier:write`). The page's own URL keeps `?status=`.
- **Dashboard:** the password change sends `currentPassword` and `newPassword` (they were snake_case, alone in the whole contract).
- `kit-detect-stack.sh` finds the framework when it is written in `Directory.Build.props`.
- Checked: the backend's 92 tests on PostgreSQL 16; the dashboard and the fullstack admin run in Chromium against it (sign-in, refresh, list, sort, page,
  filter, add, a taken code under its field, edit, delete, a read-only user); the fullstack check (543 unit tests), build and e2e (395 passed, 24 skipped by design). Not run: the integration tests through a container, and a whole
  `/wajiha-kit:setup` session with the new path.

## 1.20.0
One sign-in shape in every foundation, so one backend serves the dashboard and the fullstack admin.

- **The dashboard reads the fullstack admin's names.** Sign-in answers `{ accessToken, refreshToken?, user?: { id, username?, name? },
  tenantId?, roles?, permissions? }`; refresh sends `{ refreshToken }` and gets `{ accessToken, refreshToken? }`; logout sends
  `{ refreshToken }`. It was `access`, `refresh` and a flat `userId`. The token names are those of ASP.NET Core Identity's bearer
  token response, so a .NET backend needs no mapping. What the dashboard reads from the JWT when a field is missing is unchanged.
- The fullstack admin already read these names; it still has no refresh (a 401 ends the session) and ignores a `refreshToken`.
- The `api` profile's `http-contract.md` names the sign-in, refresh and sign-out bodies among what the kit's frontend relies on.
- `openapi-to-entities.md` describes the one shape and where to adapt another (`access`/`refresh`, `access_token`, a flat `userId`).
  The `dashboard-clinic` and `dashboard-gym` setup-eval specs keep `access`: they now exercise that adaptation (not re-run).
- Proven in a Linux sandbox: typecheck, lint, the boundary probe, format, 1401 unit tests, 18 isolated, the build. Not run: the e2e.

## 1.19.0
A backend beside the frontend: the `api` profile, hooks that work on a stack that is not a web one, and one list shape in every foundation.

- **The `api` profile.** `/wajiha-kit:setup` now sets up a project with no user interface instead of stopping on a missing
  `package.json`. `kit-detect-stack.sh` reads a .NET solution and its project files (framework, runtime, data library, test
  framework, the folders that hold a project, the dev port, the build and test commands); nothing is built or restored. The
  profile brings `CLAUDE.md`, `settings.json`, `wajiha-kit.json` and nine rules: `layers`, `domain-design`, `http-contract`,
  `openapi`, `data`, `integrations`, `api-security`, `observability` and `evidence`. The rules are stack-neutral; only the
  detection knows .NET so far.
- **`backend-reviewer`**, a new agent (15 now): layers, rule ownership, the HTTP contract and its OpenAPI, data and migrations,
  access, failure paths and tests. It reports and never edits.
- **Hooks on any stack.** `sourceTypes` in `wajiha-kit.json` (`["cs"]`) names the file types a project adds to the web ones:
  the edit hook formats and lints them with `commands.formatFile` and `commands.lintFile` (it guesses no tool), and the gate
  counts them as source. `stopGate.reviewer` names the agent the gate asks for a review (default `frontend-reviewer`; a
  value that is not an agent name falls back to it). In a project without `package.json` the gate's notices name the
  config keys to set, not an npm script. With `stopGate.tests: "all"` the gate already ran any build and test command.
- **A backend gets no UI skill.** The prompt hint and the profile's deny rules leave out the `web-*`, `dash-*`, `create-*`,
  design, performance, Playwright and browser-check skills; `kit-prune.sh` knows the profile.
- **One list shape.** The dashboard foundation reads and sends what the fullstack admin already did:
  `?page=1&pageSize=10&sort=name,asc` answered with `{ items, total, page, pageSize }` (`page` starts at 1). It was the
  Spring shape before (`content`, `totalElements`, 0-based `page`), so one backend could not serve both. `toPageCount` works
  out the page count; the two dashboard setup-eval specs moved to the same shape (the evals were not re-run).
- Proven: the dashboard's `check:full` (1401 unit tests, 336 e2e, the build) on Windows; the hook suite in a Linux container,
  1610 passed against 1602 before the hook change, the same 3 failing in both (the container has no `en_US.UTF-8` locale).
  The 7 cases for the `api` profile ran on their own. Not proven: setup on a real backend end to end, and shellcheck.

## 1.18.0
Every finding from rebuilding the kit's own website on the website foundation (40 items) is handled in the plugin.

- **The first commit works on Windows.** lint-staged runs each command on chunks of 30 files (`.lintstagedrc.mjs`,
  all three foundations), so committing a freshly copied foundation no longer fails with "The command line is too long".
- **English first needs no test edit.** Tests and e2e specs read the default language, site name and share image from
  the registry and `SITE`; languages are compared without plural suffixes; the link check accepts a `#hash`.
- **Address scheme.** `ADDRESS` in `languages.ts` (website and fullstack): a default language without a URL prefix and
  trailing slashes, used by canonical, hreflang, the sitemap, the language switcher, the router's `rewrite` and the
  301. The defaults are unchanged; both settings are tested and were checked on a real build.
- **Page text loads with its page.** Only shared text is in the entry script; each page's bundle loads in its route's
  `beforeLoad` and is sent with the server HTML for hydration, so no raw key is ever shown. Entry on the demos:
  website 94,793 to 90,875 B gzip, fullstack 95,901 to 93,176 B.
- **Website foundation additions.** `menu: false` keeps a page out of the header and footer (`MENU`); per-page and
  per-language share images (`seo({ image })`, `NAV.shareImage`), all in `public/share/` under one static-file rule;
  `SITE.defaultTheme` for a dark-first or light-first site; slug routes deeper than one segment
  (`{ segments, resolve }`); the 404 and error headings have their own keys and failed-page titles carry the site name.
- **New checks.** `scripts/source-patterns.test.ts` refuses an internal `<a href="/...">` and an ungated `infinite`
  animation; a token-contrast unit test; `check:css` also catches `translateX`, `transform-origin` left/right and
  sideways gradients; `check:tooling` lists files through git; `check:bundle` prints "measured + 4%" per page and names
  the page to remove on a 404. Idle prefetch of menu pages with `router.preloadRoute` (off on save-data and 2G).
- **Fixed in fullstack.** Tailwind skipped `src/features/site`, so some utilities were missing from the build and the
  sticky header covered the article's back link (the navigation e2e test failed on main too).
- **Rules match the lint**, and new recipes: a site with no form, build-time content, area stylesheets in
  `@layer components`, per-item values under the strict CSP, transform-only fills and drifts, pausing loops without
  `!important`, shared component stylesheets, identity tokens, promoting a piece to shared, writing a route file while
  `npm run dev` runs. `npm run fmt` skips `brand/` and `design/`. jsdom stubs for the observers and scrolling.
  Setup explains English-first wording, the first commit, and that the rules load only in the project folder.

## 1.17.2
Setup reads an OpenAPI link reliably.

- **An OpenAPI link goes straight into `docs/api/openapi.json`.** A real run first downloaded it to a temp folder, was
  refused there, and then wrote a guessed spec from the project description. Now the download lands in the project, and
  when a link or a file the user gave can't be read, setup stops and asks for it: it never builds screens on a guessed
  backend. A draft spec is only for a user who said there is none yet.
- The mappings for removing the demo words stay out of `.claude/`, which the kit's guard protects.
- Proven end to end: a dashboard with its OpenAPI given as a link and its design as two images, and a website with its
  design as an image and a font that doesn't exist, both pass every check (`scripts/setup-eval/`: `dashboard-gym`,
  `website-florist`).

## 1.17.1
Windows fixes found by running the full hook test suite there.

- **Skill hints work in a Windows checkout.** Git for Windows turns line endings into CRLF, which left a `\r` on every
  trigger pattern, so no prompt ever got a hint. The repository now keeps LF everywhere (`.gitattributes`), and both
  readers drop a trailing `\r`.
- **A skill's own references open without a prompt on Windows.** The `C:\` path from Claude Code never matched the
  plugin's own path; `.`, `..` and `//` steps are still judged on the path as sent.
- **The shipped i18n validator finds locale files on Windows.** It reported 0 bundles and passed, so the edit hook never
  caught a missing or empty translation in an existing project (the three foundations' own validators were not affected).

## 1.17.0
A new project from five plain questions, on one of three verified foundations; a smaller kit; the hooks work on Windows.

- **Skills 41 to 32.** Removed `typescript-advanced-types`, `web-design-guidelines`, `explain`, `fix-everywhere` and
  `i18n-conventions` (their short essentials moved into `scope.md` and `i18n.md`). Merged `branch-status` into `sync-main`,
  `pr-link` into `commit-push` ("link pr" prints the compare link and a PR description, no commit needed),
  `tanstack-query-key-conventions` into `create-hook` (`references/query-keys.md`) and `vercel-react-best-practices` into
  `performance` (`references/react-rules.md`, the rules that fit Vite and TanStack Start). The old trigger phrases, Arabic
  included, now fire the surviving skill.
- **Hooks 10 events to 8.** Removed the failed-tool log (nothing read it) and the macOS-only desktop alert.
- Every skill description is 300 characters or fewer; two agents no longer list their MCP tools twice.
- The `react` profile's `forms`, `data-and-state` and `routing` rules load only for matching files. `quality-bar.md` lost
  its repeated "before you say done" list; `scope.md` states the live site and deploy config once, in `CLAUDE.md`.
- **New project path in `/wajiha-kit:setup`.** *New project* in an empty folder asks five plain questions (project type, "tell me about your project", design, OpenAPI link or file,
  languages), shows a summary, then copies the dashboard, website or fullstack foundation from `starters/`, writes `CLAUDE.md`, `.claude/rules/`, `settings.json` and
  `wajiha-kit.json`, replaces the demo content with the user's pages and entities (from `docs/api/openapi.json` when given), applies the design and runs the foundation's checks
  until green. The details are in `skills/setup/references/` (no new skill, agent or hook). Run for real with headless Claude Code sessions on three
  fictional projects (a dashboard, a website, a site with an admin; `scripts/setup-eval/`): each passed all checks (config, rules, demo removed, leak sweep,
  languages, typecheck, lint, format, tests, i18n, build) in two runs in a row.
- **The three foundations** (`starters/dashboard`, `starters/website`, `starters/fullstack`) went through three rounds of expert critique with an
  independent check of every finding; the last round found no high-severity issue in any of them.
- **The templates for existing projects teach what the foundations do:** single-flight submits by a ref, delete forgets the record's queries,
  language in the URL with hreflang, splat 404s with noindex, CSP nonce and cache headers, per-request i18n, e2e on the real production server.
- **Windows.** The edit hook formats and lints again (it compared `C:\proj\src\a.ts` with `/c/proj` and skipped every file); the mode guard reads
  `C:\` paths; the shell guard allows deletes inside the project; the Stop gate runs the whole suite when a change is too wide for one command line.
- Run `/wajiha-kit:setup` again to get the changed rules: copied rules don't update by themselves.

## 1.16.0
Run `/frontend-kit:setup` again to get the new rules: copied rules don't update by themselves.

- **Any stack.** How code is split is the rule: one job per unit, view / state / data / pure logic apart, one direction,
  one owner. Folder trees, file names, languages and libraries in the rules and skills are examples. Who decides: what
  the user said, then the project's own pattern, then the framework's convention, then the kit's example.
- **The project map.** `project.md` gets a table: for each role, where it lives and one real example file. Setup fills it
  from the code and the user approves it; an example layout is offered only to an empty project. Outside React, setup no
  longer copies React rules or offers TanStack, Zustand or react-hook-form.
- **create-store, create-component, create-form and create-hook** start from the project's nearest example, with a short
  reference per stack (React, Vue, Svelte, Angular, plain). The TanStack, Zustand and react-hook-form detail moved into
  their `references/`, read whenever that library is installed, also beside existing code, so website and dashboard
  projects keep it. The query example passes the abort `signal`, and the persisted store example has a `version` and
  keeps only stored values that are still valid. Measured in real sessions on five
  stacks, a project with no shared state yet (10 runs each): no new or uninstalled dependency in 10 (8 before), the
  project's own storage helper reused in 10 (4 before), the state in the cart's feature folder in 4 (0 before; the rest
  used an existing shared folder, as before, once a new one). Component, hook and form: imports only of installed
  packages in 15 of 15 (10 before). A real dashboard: `tsc` passes in 6 of 6, as before.
- **Skills read their own files.** A skill's `references/` lie outside the project, so Claude Code asked for each one
  (and refused them in non-interactive runs): the dashboard and website skills' full examples never loaded there. The
  file guard now allows a Read of the plugin's own skill files, and nothing else: a path with a `.` or `..` step or a
  `//` gets no approval, links are followed, and a dot name below `skills/` is refused. Checked in a real session with the
  plugin installed under `~/.claude/plugins/`.
- Setup runs its own scripts and reads the templates without a prompt for each.
- The profile `react` keeps its name for compatibility: it is any other frontend, in any stack. JSX is written only
  where the framework uses it (React, Preact, Solid).
- `structure.md`: the project decides places, names and libraries; the principles decide how new code is written and
  split, also where existing code breaks one (the report says so). No barrel files, a page's view gets its data from
  one place, and size limits are a reason to look. An empty row of the project map means: follow the nearest code.
- Setup's detection table lists what `kit-detect-stack.sh` really detects (Nuxt, SvelteKit, Angular, Pinia, vue-i18n…).

## 1.15.4
- Updates are described as they work. `/plugin marketplace update` alone never updated the installed plugin, and
  `autoUpdate` does nothing outside interactive sessions or where updates are disabled, as in the Claude desktop app.
  By hand: `claude plugin marketplace update frontend-kit && claude plugin update frontend-kit@frontend-kit`.
- `/frontend-kit:setup` ends with `kit-update-check.sh` and says whether updates will arrive by themselves.

## 1.15.3
- **Data loss fixed, update before you run the hook self-test.** In 1.15.2 and earlier, when no temp folder could be made
  `test-hooks.sh` took the folder it was started in for its temp folder: it wrote fixtures there and deleted it at the
  end, `.git` and uncommitted work included. It now stops before any write or delete unless it has the folder mktemp just
  made. The same check is in `mode-test.sh` and `scripts/e2e-bench.sh` (which could also copy from or to the root of the
  disk). All three ignore a `GIT_DIR` inherited from a git hook, which sent their git commands to the caller's repository.
- The hook self-test no longer depends on the project that lends it `node_modules`: it writes its own lint and format
  configs and uses the kit's validator. It failed on a project without an oxlint config.
- `scripts/validate-repo.sh` runs `scripts/test-temp-safety.sh`, which keeps this from coming back.

## 1.15.2
- The bundled Chrome DevTools MCP server no longer sends to Google: usage statistics are off (`--no-usage-statistics`),
  and so is the CrUX lookup that sent the URLs of traced pages (`--no-performance-crux`). Performance traces report lab
  data only, without real-user field data. Chrome's own traffic and the server's npm update check are not affected.

## 1.15.1
- The bundled browser MCP servers are pinned to checked versions instead of `@latest`: `chrome-devtools-mcp` 1.12.0 and
  `@playwright/mcp` 0.0.84. Both are outside the ranges of the published advisories at the time of pinning. They need
  Node 20.19 or later (chrome-devtools), and move only with a kit release.

## 1.15.0
Needs Claude Code 2.1.295 or later. Run `/frontend-kit:setup` again: rules and settings already copied into a project do
not update by themselves.

- **The gate works in any folder.** Without `srcDirs` (or when none of its folders exists) the Stop gate and post-edit see
  code wherever it is: before, code outside src, app, pages, components and lib passed a failing typecheck unseen. Vue,
  Svelte, Astro, HTML and SCSS files are formatted and linted. Vue and Svelte are typechecked with `vue-tsc` and
  `svelte-check` when installed (a sound project was blocked by tsc before). Detection knows Vue, Nuxt, SvelteKit,
  Angular, Astro and Solid. An ESLint without a config is a note, not an error.
- **Working modes** (`/frontend-kit:mode`): maintenance, upgrade, freeze, and per checkout hotfix, read-only and prototype,
  beside new, existing and refactor. The default adds nothing. A guard rail, not a sandbox. New skill `upgrade-mode`, new
  output style "Audit report".
- **Agents:** four new read-only ones (frontend-security-reviewer, i18n-rtl-reviewer, seo-auditor, upgrade-analyst). Every
  agent's tools match its prompt, the plugin's own MCP tool names work, and the prompts follow the project's stack and
  languages. `planner` no longer has Bash.
- **Rules:** five new shared ones (accessibility, security, formatting, dependencies, typescript) and two for the react
  profile that setup copies only for their stack (nextjs, react-router). Corrected: stale library APIs, `noindex` without
  a robots `Disallow`, Tailwind logical names, Arabic plurals, WCAG 2.2 target size.
- **Guards:** live hosts are seen behind `npx` and the like and in the plugin's own browser tools. A recursive delete
  through a variable is refused (`$CLAUDE_PROJECT_DIR` is empty in the Bash tool). Shell writes follow the file rules, a
  recursive search over a `.env` is refused, and so are code piped into a shell, publish and deploy, another package
  manager's install, `git stash drop`, `gh release create` and `gh workflow run`. Nine switches under `guards` in
  `frontend-kit.json`. A change that loosens the kit's protections is put to the user, and refused where nobody can be
  asked. Fewer false refusals: `ENV=…`, a worktree from main, read-only registry commands, Monitor WebSockets.
- **Settings templates:** installs are asked for, the `git fetch` and `git stash` pre-approvals are narrow, more secret
  files are denied, and `Edit(./server/**)` left the deny list (`protectedPaths` still holds it).
- Not yet covered: `.astro` files without the project's own typecheck, lint of files changed through Bash, guards on
  Windows. The four new agents' evals have not been run.

## 1.14.3
- The skill hint understands Arabic: standard, Iraqi, English words in Arabic letters, and English inside Arabic. One
  spelling for hamza forms, ة/ه, ى/ي and diacritics; attached prefixes and endings come off (`skill-triggers-ar.txt`,
  `arabic-hints.awk`). On 114 Arabic requests not seen while the rules were written it named the right skill for 95
  (18 before; English: 77 for the same requests, unchanged), with 5 false hints on 123 unrelated prompts (14 before).
  Those five were then fixed.
- Everyday talk stays silent (`شلون` or `ليش` alone no longer suggests `explain`), while the same words in an app's domain
  (a restaurant, a bank, a school) still get hints.
- A project's own skill with an Arabic description can be hinted. The hook gives the same answer in every locale and
  stays inside its timeout on long pastes (it reads the start and the end).
- `validate-repo.sh` fails when a skill lacks a trigger in either language or an Arabic rule names a group that is not
  defined.

## 1.14.2
- Start dashboard: two causes of React error #418 on a direct load, reproduced and fixed in a real app. Text in the
  prerendered shell stays in the default language until hydrated (English users landing on `/403` through a redirect hit
  this every time), and an unknown URL is a catch-all route `$.tsx` (every bad URL hit it, in both languages).
  `framework.md`, `structure.md`, `testing.md` and the variant's `CLAUDE.md` say so. An app set up earlier gets the rules
  by re-running setup; its code needs the two changes.
- Docs and descriptions: 39 skills, 9 hook events, 60 of 62 evals, four profiles, install from GitHub, the guards' limits.
  `validate-repo.sh` fails when those counts or profiles go stale.

## 1.14.1
- `guard-bash` reads a command the way the shell does (`shell-words.awk`: quotes, line continuations, heredocs,
  substitutions, keywords, subshells) and follows code handed to another command (`bash -c`, `eval`, `xargs`,
  `find -exec`, `git rebase -x`, git aliases). Closed: git's abbreviated options (`--forc`, `reset --har`), `checkout -f`,
  `switch --discard-changes`, cherry-pick / revert / am / pull onto a protected branch, `core.hooksPath` through
  `git config`, `heads/main` and wildcard refspecs, GraphQL PR creation, `find -delete`, capitals in hosts and file names.
- Fewer false blocks: a commit message may name a blocked command, `git checkout -b x && git commit` works from main,
  quoted paths with spaces work with `rm`, reading pull requests through `gh api` is allowed.
- A push or a recursive delete whose target is a variable is refused (write the name out). So is what can't be checked
  inside the hook's timeout (a command over 100 KB, a single word over 16 KB): a hook that times out lets it through.
- `guard-paths` follows links and ignores case (`.ENV`, `.GITHUB/`); `guard-url` ignores a trailing dot and capitals.
- The Stop gate also checks work committed during the session, changes that only delete files, Arabic file names and a
  project nested inside its repository. Committing what just passed does not run it again.
- `post-edit` shows oxlint warnings for route files such as `$id.tsx` and `[id].tsx`.
- Guard messages don't assume husky; the PR message reads the compare link from the origin remote.
- Settings templates allow `git rebase` only in its plain forms, because `git rebase -x` runs any command. A project
  set up earlier keeps its old rule until setup is run again; the guard covers it meanwhile.
- The repo checks take private names from a git-ignored `.private-names`.

## 1.14.0
- Every playground is now a complete app with at least five routes, built by real kit sessions (cost no object): the Next.js and
  TanStack Start dashboards have six areas each; `fresh-next`, `fresh-rr`, `fresh-vite-ts`, `fresh-vite-js`, `classic-jest` and
  `mono` are Bazaar storefronts (home, products with URL state, product detail, login with a safe `redirect`, account, order
  detail, 404; 75-122 tests each, build green); `legacy-messy` grew in its legacy style without the kit. Their reports drove this release.
- The generic `react` profile stopped assuming TanStack: `routing.md` has React Router (data and framework mode) and Next.js
  App Router sections (Cache Components, `next typegen`, 404 status, title templates, pre-hydration forms); `react.md` and
  `naming.md` say their router lines are TanStack's; `testing.md` covers Jest, `createMemoryRouter`, the one allowed
  `next/navigation` stub, `navigator.locks` and the route-file test ignore pattern.
- New `react/rules/auth.md` for apps that hold their own tokens, from the bugs the reviewer found in every build: single-flight
  and cross-tab refresh with `navigator.locks` and a timeout, rotation is not a new user (key tab sync on a session id), only a
  real rejection ends a session, a session epoch so a late refresh cannot undo sign-out, cache reset, no redirect ping-pong,
  an internal-only `redirect` parameter (`/.//evil.com`), pre-hydration forms.
- Rules load where the code is: globs match a monorepo's `apps/*/src`, Next's and React Router's `app/` and `.jsx`/`.js` files.
  Rules for no-i18n-library and plain-CSS projects, so they stop demanding Arabic strings and Tailwind utilities.
- Setup: rewrite rule globs to `srcDirs`, write the real `commands` (typecheck, lint, test, build, dev), search for leftover
  `{{`; the `task` skill stays on a branch that already carries the setup; `verify` and `dev` read the project's commands;
  `create-form` and `create-store` allow a project without react-hook-form or Zustand; `frontend-dev` and `frontend-reviewer` read
  the stack from `frontend-kit.json`.
- Hooks: a project with no `build` script may get one (an existing one stays protected); oxlint no longer warns about route files.
- Mock API: orders carry `currency`, order items carry the product `slug`; an `analyst` demo account has no `orders.view`.

## 1.13.0
- The Next.js and TanStack Start dashboard variants now follow a merged folder structure: the kit's feature-first ownership
  rules plus the layout of two production projects. Next takes a production Next.js site's shape (`layouts/`, `components/{modals,wrappers,cards}`,
  `contexts/`, `config/`, `i18n/`, `api/{client,errors,services}`, `loading.tsx` per route group); Start takes a production
  TanStack Start portal's shape (one `src/shared/` root for everything global, `layout/<shell>/`, flat `features/`,
  `tabs/` and `steps/`). Each variant has a `rules/structure.md` with the tree, a path map from the names the shared rules
  and skills use, and the rules that decide. Folder structure only: no locale in the URL, no barrels.
- Both variants were then migrated and grown by real kit sessions to six areas each (Overview, Orders, Products, Customers,
  Staff, Settings) with detail pages: Next 290 unit + 40 e2e, Start 138 unit + 70 e2e, `check:full` green, reviewer findings
  fixed. Their reports fed fixes: the path map covers `api/core`, app-wide services, `layouts/errors` and the shell shape;
  structure files load for more folders; the shared dashboard rules point to the path map.
- Skills: examples use named container exports (`naming.md`), `dash-create-*` read the path map, route regeneration and
  `loadFeatureLocale` are marked conditional, setup copies and describes the new rule.

## 1.12.0
- Playwright e2e on all three dashboard frameworks, written by real kit sessions against fake-API route mocks:
  Vite (32 tests, incl. a role without `orders.view` sent to `/403`), Next.js (18 tests, 90/90 over a 5x repeat) and
  TanStack Start (22 tests, 110/110). Each covers sign-in with the redirect param, the areas, URL state surviving
  reload and back, viewer vs admin action, the `/403` redirect (also after signing in through the form) and axe in
  Arabic and English. `npm run check:full` passes on both new ones.
- `testing.md` gained "Dashboard specifics": the API URL is baked at build time so the fake URL goes into the build;
  Next runs `next build && next start` into its own `distDir`; Start serves `dist/client` with a `_shell.html` fallback
  (not `vite preview`, not `--outDir`); name the fixture callback `provide`; check the e2e port before touching code when
  every test fails (a foreign dev server on the port made a whole suite red, silently, through `reuseExistingServer`).
- The Start variant ships `e2e/serve-spa.ts`; setup copies a variant's `e2e/` files. `react.md` no longer says "no
  Next.js" without naming the variant; the Playwright Next.js reference warns about the baked `NEXT_PUBLIC_*` values.

## 1.11.2
- The TanStack Start dashboard variant was built end to end by a real kit session (login, shell, orders list with URL
  state, detail with a permission-guarded status change, `/403`, Arabic/English): typecheck, lint, 72 tests and `vite build`
  (SPA shell `_shell.html`) pass; sign-in redirect, viewer vs admin action and `/403` were checked in a browser. The session
  found a hydration mismatch for English users on reload; `framework.md` now describes the custom client entry that
  restores the session and language before hydrating.

## 1.11.1
- The Next.js dashboard variant was built end to end (login, shell, orders list with URL state, order detail with a
  permission-guarded action, `/403`, Arabic/English) by a real kit session: typecheck, lint, 101 tests and `next build` pass,
  and the sign-in, redirect, viewer-vs-admin action and `/403` were checked in a browser. It used `dash-create-route`,
  `-table`, `-filter-bar`, `-detail`, `verify` and the reviewer agent.
- `routing.md` (Next) gained a testing section (memory App Router, no `vi.mock('next/navigation')`).
- Setup tells the user to commit the kit files before the first task (the first task otherwise stops to ask).

## 1.11.0
- The `dashboard` profile now runs on three frameworks, chosen in `/frontend-kit:setup` (question 2b): Vite + TanStack Router
  (as before), TanStack Start in SPA mode, or Next.js (App Router). The variants live in
  `templates/dashboard/variants/<variant>/` and replace only the router-bound parts (`CLAUDE.md`, `routing.md`,
  `error-monitoring.md`, a `framework.md` for Start, and the `stack` / `generatedPaths` config). Tables, forms, permissions, the API
  layer and the `dash-*` skills are shared.
- `dash-create-route` has a Next.js reference (`references/next-routes.md`): thin pages, `proxy.ts` + layout guards,
  zod over `useSearchParams` with a `useListSearch` helper, no loaders.
- `validate-repo.sh` checks every variant (150-line cap, config, rule frontmatter, mentioned in the setup skill).

## 1.10.0
- `examples/`: seven reference projects (three from real runs of the skills, four generated with the detection script).
- The package manager is read from `package.json` (`packageManager`) when there is no lockfile.
- `/frontend-kit:setup` writes `.claude/frontend-kit.json` first and stops when Claude Code refuses a write in `.claude/`,
  so unadapted rule files are never left behind; running it again finishes the job.
- Repository tidy-up: this changelog, `docs/TESTING.md`, a docs index, a rewritten README, example checks in `validate-repo.sh` and CI.

## 1.9.0
- Monorepos: `kit-detect-stack.sh` reads pnpm/npm/yarn workspaces and lists the packages as `apps` (with `cwd`); the Stop
  gate runs an app's related tests inside its package.
- `kit-scope-rules.sh` also moves the paths written in a rule's text, not only its `paths:` globs.
- Setup no longer claims that denied skills disappear from Claude's list (they are blocked, not hidden; verified).
- First end-to-end run with real Claude sessions: setup (react, fullstack, refactor, new), scoped rule loading, deny rules, live hooks.

## 1.8.0
- The `frontend-status` plugin was removed from the marketplace (not a target of the kit).

## 1.7.1
- `quality-bar.md` ends with a five-point "before you say done" checklist; `post-edit.sh` warns on `any`, `as any`,
  `as unknown as` and `@ts-ignore` without needing a linter.
- Benchmark: rubric 90/90 with the kit against 81/90 without; heldout evals 98%.

## 1.7.0
- Evals for every skill (trigger cases), quiet and no-autofire cases, explicit agent-quality cases; `scripts/e2e-bench.sh` and
  `scripts/bench-judge.sh` (kit against bare, scored by the project's checks and a rubric judge).
- Skill descriptions tuned by measurement (`create-component`, `create-store`, `create-hook`, `task`).
- A solution-style `tsconfig.json` is checked with `tsc -b`; source folders are detected when `srcDirs` is not set;
  `kit-detect-stack.sh`.

## 1.6.x
- `fullstack` profile and `apps` in `frontend-kit.json` (a site and an admin in one tree): per-app commands, scoped rules
  (`kit-scope-rules.sh`), skills of both apps stay available. (1.6.0)
- `kit-package-scripts.sh` adds only the scripts the project's own tools support; an `AGENTS.md` is imported, not copied. (1.6.1)

## 1.5.0
- Setup sends one proposal and waits for approval before writing; `kit-prune.sh` moves another profile's rules to
  `.claude/kit-backup/`; settings templates deny the other profile's skills with `Skill(frontend-kit:<name>)`.

## 1.4.0
- Stack-neutral `react` profile; setup asks "new / existing / refactor", then the kind of project; stack detection; hooks work with
  oxlint/eslint/biome, oxfmt/prettier/biome, vitest/jest and any source folder; `refactor-mode` skill.

## 1.3.0
- After a passing Stop gate, one code review by the `frontend-reviewer` agent (Opus). `claude plugin eval` cases for RTL.

## 1.2.x
- `skill-suggest` (names the skills that fit each prompt), `commit-gate`, `stopGate.tests: "all"`, settings templates declare
  the marketplace with `autoUpdate`; plan mode points at a personal `/spec` skill (1.2.1).

## 1.1.x
- Fixes from the first bench (mock API, website, dashboard): wrong facts in rules, hook false positives (oxlint "no files",
  ar/en parity mid-edit), shipped `validate-i18n.ts`, theme and lint baselines, new rules and skills; repo checks and CI.

## 1.0.0
- First marketplace: the `frontend-kit` plugin (skills, agents, hooks, templates) and `/frontend-kit:setup`.
