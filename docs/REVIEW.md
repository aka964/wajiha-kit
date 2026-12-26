# Project review guide (1.17.2)

A guide for reviewing the whole repository at tag `v1.17.2`: a map of every part, then phase 1 in detail. Phase 1 is the
first release for people who don't write frontend: someone with no frontend experience, a junior, a backend developer who
needs a modest UI. They answer five plain questions and get a real, checked project on a fixed stack. It shipped as
**1.16.0 → 1.17.2**.

Contents: [Get it](#get-it) · [The whole repository](#the-whole-repository) · [What phase 1 is](#what-phase-1-is) ·
[Review order](#review-order) · [Try it yourself](#try-it-yourself) · [What was proven](#what-was-proven) ·
[Decisions to check](#decisions-to-check) · [Not done or not proven](#not-done-or-not-proven)

## Get it

```sh
git fetch --tags && git checkout v1.17.2                 # the exact state reviewed here
git log --oneline fb82f2e..v1.17.2 -- plugins scripts    # every phase 1 commit (1.16.0 was fb82f2e)
git diff -M --stat fb82f2e v1.17.2 -- plugins scripts ':(exclude)plugins/wajiha-kit/starters/**'   # the kit, without the starters
```

`-M` matters: the plugin folder was renamed (`plugins/frontend-kit` → `plugins/wajiha-kit`), and without it every file
shows as new. Outside the starters the kit changed about 640 files (+4,900 / −10,300 lines: the cleanup removed more than
it added). The three starters are new: about 1,330 files.

## The whole repository

Sizes are tracked files and lines at `v1.17.2`. "Look for" is where a review pays off most.

| Part | Files / lines | What it is | Look for |
| --- | --- | --- | --- |
| `plugins/wajiha-kit/starters/dashboard/` | 751 / 77k | The dashboard foundation (Vite SPA) | Folder rules (`STRUCTURE.md`), the reference entity `src/features/dashboard/suppliers/`, tokens in `src/style/tokens/`, lint boundaries (`npm run lint:probe`) |
| `plugins/wajiha-kit/starters/fullstack/` | 388 / 32k | Site + admin in one TanStack Start app | That no admin code reaches a public page (`check:boundaries`, `build:proof`, `check:maps`), session handling in the admin |
| `plugins/wajiha-kit/starters/api/` | added in 1.21.0 | The backend foundation (ASP.NET Core, PostgreSQL) | `src/Starter.Api/Http/` (the one error body), `Auth/` (refresh token rotation), `tests/Starter.IntegrationTests/` (the contract as tests) |
| `plugins/wajiha-kit/starters/website/` | 192 / 16k | The public site foundation (TanStack Start SSR) | `src/start.ts` (CSRF, canonical redirect, headers), SEO in `src/shared/lib/seo/`, the bundle budget |
| `plugins/wajiha-kit/skills/` | 189 / 101k | 32 skills | Your own skills first: `setup` (the biggest: `SKILL.md` + `references/`), `dash-*`, `web-*`, `create-*`. About 95k lines are two bundled third-party skills, `ui-ux-pro-max` (data tables) and `playwright-best-practices`: check them for licence (`THIRD_PARTY_NOTICES.md`), not line by line |
| `plugins/wajiha-kit/scripts/` | 34 / 12k | The hooks and their helpers | `guard-bash.sh` (the shell guard, the largest), `guard-paths.sh`, `stop-gate.sh`, `post-edit.sh`, `lib.sh`; `test-hooks.sh` is the suite |
| `plugins/wajiha-kit/hooks/hooks.json` | 1 / 184 | Which hook runs on which event | That every guard covers the tools it should |
| `plugins/wajiha-kit/templates/` | 62 / 5.6k | Rules, `CLAUDE.md` and settings for existing projects, per profile | That they agree with the foundations (aligned in 1.17.0) |
| `plugins/wajiha-kit/agents/` | 14 / 1.2k | Reviewer, security, i18n/RTL, SEO, accessibility, planner and other agents | Tool lists and when each is used |
| `plugins/wajiha-kit/evals/` | ~250 small files | Prompt + grader evals for skills and agents (`dev`, `heldout`, `info`) | Whether the triggers still match the 32 skills |
| `plugins/wajiha-kit/` (root) | 6 | `plugin.json` (version), `README.md`, `LICENSE`, `THIRD_PARTY_NOTICES.md`, `output-styles/` | Version and the README's install steps |
| The website | its own repo | www.wajihakit.com and the brand (logo, identity) live in [DiyarFirasmusa/wajiha-kit-site](https://github.com/DiyarFirasmusa/wajiha-kit-site); it reads this repository when it builds | That what it says matches the plugin |
| `examples/` | 148 / 7.5k | 7 projects showing what setup writes for existing projects | That they still match the templates (they predate the 1.17.0 alignment) |
| `scripts/` | 23 / 3.7k | Repo checks (`validate-repo.sh`), the setup evals (`setup-eval/`), bench and eval helpers | `setup-eval/README.md` for what each check proves |
| `docs/` | 5 | Development, testing, the template contract, this guide | `DEVELOPMENT.md` roadmap against phase 1 |
| Root | — | `README.md`, `CHANGELOG.md`, `SECURITY.md`, `LICENSE`, `.claude-plugin/marketplace.json`, `.gitattributes` (LF everywhere), `.github/workflows/ci.yml` (blocked by billing) | The CHANGELOG sections 1.17.0 and 1.17.2 |

## What phase 1 is

| Part | Where | What it does |
| --- | --- | --- |
| New-project path | `plugins/wajiha-kit/skills/setup/references/new-project-flow.md` | Five questions: what to build, "tell me about your project" (one free answer), design, the OpenAPI link or file, languages. Then a summary and "shall I start?". The name is proposed from the second answer. |
| Three foundations | `plugins/wajiha-kit/starters/{dashboard,website,fullstack}/` | Real projects, not templates: each has its own `CLAUDE.md`, `.claude/rules/`, `STRUCTURE.md`, tests and checks. Setup copies one and replaces the demo content. Stack and tooling are fixed; the content is the user's. |
| Backend foundation | `plugins/wajiha-kit/starters/api/`, `skills/setup/references/backend-foundation.md` | A .NET API that serves the shapes the frontends read. Setup copies it alone, or as `api/` beside a frontend in `web/`. |
| Foundation facts | `skills/setup/references/foundations.md` | Per foundation: what to copy, the demo paths to delete, the demo words, ports, the config it writes. |
| OpenAPI → screens | `skills/setup/references/openapi-to-entities.md` | Reads the spec (file or link), builds an entity per resource: list, form, detail, mocks, permissions. |
| Design intake | `skills/setup/references/design-intake.md` | Figma link, images, or a site the user likes → the foundation's colour and font tokens. |
| Templates for existing projects | `plugins/wajiha-kit/templates/` | Now teach what the foundations do (single-flight by a ref, delete forgets the record's queries, language in the URL, CSP nonce, per-request i18n). |
| Hooks | `plugins/wajiha-kit/scripts/` | Guards and gates; Windows fixes in this phase (see the CHANGELOG, 1.17.0 and 1.17.2). |
| Smaller kit | `plugins/wajiha-kit/skills/`, `agents/` | Skills 41 → 32, hook events 10 → 8, every skill description 300 characters or fewer. |
| Setup evals | `scripts/setup-eval/` | Runs the new-project path for real, headless, on five fictional projects, and grades the result with 21 objective checks. |

## Review order

1. **The user's side first.** Read `new-project-flow.md` top to bottom as the person answering: are the five questions
   plain, is the summary clear, is the end report something a non-developer understands?
2. **One foundation, deeply.** Start with `starters/dashboard/`: `CLAUDE.md`, then `STRUCTURE.md`, then one feature
   (`src/features/dashboard/suppliers/`, the reference entity every new entity copies), then `.claude/rules/`. Ask: would
   you be happy to maintain this code for a year?
3. **The other two foundations**, looking only at what differs: `starters/website/` (TanStack Start SSR, `/ar` and `/en`
   in the URL, CSP nonce, bundle budget) and `starters/fullstack/` (one app, the admin under `/{lang}/admin` with
   `ssr: false` and noindex, boundary checks that keep admin code out of public pages).
4. **How setup changes a foundation:** `foundations.md` and `openapi-to-entities.md`. This is where a new project is made
   from the user's answers.
5. **The templates for existing projects** (`templates/`): the diff since 1.16.0 is short and each change names the
   foundation file behind it in its commit message.
6. **Hooks:** `git log --oneline fb82f2e..v1.17.2 -- plugins/wajiha-kit/scripts` — mostly Windows fixes, each with the
   reason in the message.
7. **The evals** (`scripts/setup-eval/README.md`): what each check proves, so you can judge the results below.

## Try it yourself

In an empty folder, with the kit installed (`/plugin marketplace add DiyarFirasmusa/wajiha-kit`, then
`/plugin install wajiha-kit@wajiha-kit`; in the Claude desktop app, send Claude one message asking it to install the kit):

```text
/wajiha-kit:setup
```

Choose *new project* and answer the five questions. To run the foundations' own checks by hand:

```sh
cd plugins/wajiha-kit/starters/dashboard && npm ci && npm run check && npm run build        # website / fullstack: npm run check, then the build
```

Re-run the proofs:

```sh
node scripts/setup-eval/run.mjs --dry-run                                  # free: server, prompts, approver decisions
node scripts/setup-eval/run.mjs --scenario website-bakery --runs 1 --keep  # one real run (calls the API, capped by --budget)
KIT_TEST_PROJECT=plugins/wajiha-kit/starters/dashboard bash plugins/wajiha-kit/scripts/test-hooks.sh   # after npm ci there
```

## What was proven

**Foundations: three rounds of expert critique.** Each round had specialist critics, then an independent verifier that
tried to refute every finding before anything was fixed (it refuted some and corrected some fixes), then a full re-check.
The rule was to stop when no high-severity issue remained.

| Round | Dashboard | Website | Fullstack |
| --- | --- | --- | --- |
| 1 | large fixes | large fixes | large fixes |
| 2 | 0 high (6 medium fixed) | 0 high (6 medium fixed) | 1 high, fixed (a reload with an expired token got stuck; an e2e fails without the fix) |
| 3 | — | — | 0 high, 0 medium |

**Setup, end to end.** Each run is a real headless Claude Code session in an empty temp folder with the five answers, the
kit's guards on, and a cooperative approver standing in for the user (`approver.mjs`). Pass means all checks are green.

| Scenario | Foundation | What it covers | Result |
| --- | --- | --- | --- |
| `website-bakery` | website | five pages, Arabic and English, no backend | green twice in a row |
| `fullstack-training` | fullstack | site pages and admin entities, OpenAPI file | green twice in a row |
| `dashboard-clinic` | dashboard | three entities, OpenAPI file, Arabic only | green twice in a row |
| `website-florist` | website | design from an image, a font that doesn't exist | green |
| `dashboard-gym` | dashboard | OpenAPI **link**, design from two images | green (run 1 found that setup wrote a guessed spec when the download was refused; fixed in 1.17.2) |

**Hooks:** the full suite (about 1,600 checks) ran on Windows. It found four real Windows bugs, all fixed in 1.17.0 and
1.17.2: the edit hook never formatted or linted, skill hints never matched (CRLF), a skill's own references always asked,
and the shipped i18n validator found no locale files. The 19 checks that still fail on Windows need file symlinks, an
executable bit, Git Bash not rewriting `/` paths, or Linux speed. None is a kit bug, but they are only proven on Linux or
macOS, which have not run this version yet (see below).

## Decisions to check

- **Fixed stack per project type.** Dashboard: Vite 8 SPA, React 19, TanStack Router and Query, Zustand,
  react-hook-form + zod 4, Tailwind 4 with Base UI, i18next, MSW, Vitest, Playwright + axe. Website: TanStack Start SSR.
  Fullstack: the website's stack with the admin inside it.
- **One app for site + admin**, not a monorepo (critics and the verifier both recommended against a monorepo).
- **The kit never commits**, and it starts the dev server at the end.
- **Light and dark mode both, permissions from OpenAPI or a simple default, deploy later:** never asked.
- **Existing projects still get the older setup questions** (what are we doing, project kind, framework). Only new
  projects get the five.
- **No draft OpenAPI when the user gave a link or a file that can't be read:** setup stops and asks.

## Not done or not proven

- **CI** on GitHub is blocked by billing, so nothing runs on its own yet.
- **Linux and macOS** have not run the hook suite for this version.
- **"A site I like" as the design answer** was not tested: Claude Code's WebFetch can't reach a local test server.
  Images are covered.
- **Figma as the design answer** was not tested (it needs the Figma tools connected).
- **Docker** was never built.
- **Existing projects** set up with the new templates have no end-to-end eval yet (phase 2).
