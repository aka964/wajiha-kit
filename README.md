# wajiha-kit

**A plugin that makes your coding assistant work like a frontend team.**

[Website](https://www.wajihakit.com) · [العربية](https://www.wajihakit.com/ar/) · [Documentation](https://www.wajihakit.com/docs/)

- **What is it?** A Claude Code plugin for frontend projects in any stack, React and TypeScript first-class: written
  know-how, standards, reviewers and automatic guards.
- **What does it do?** Your assistant builds pages, tables and forms the way your project already does them. Known
  dangerous commands are refused. Its code is typechecked, tested and sent for review.
- **How does it work?**
  1. Install it once. Setup adapts it to your project.
  2. Ask in your own words. The assistant follows the matching guide.
  3. Checks run by themselves, and you approve the commit.

The marketplace has one plugin, `wajiha-kit`. It gives a project the conventions, workflows and guard rails a good
frontend team would write down, and enforces the ones that can be enforced.

| What | Count |
| ---- | ----- |
| Skills (create a component, form, table, route, store, hook; verify, review, refactor, commit, modes, ...) | 32 |
| Agents (frontend and backend developer, reviewer and security auditor, bug hunter, SEO and accessibility auditors, planner, test engineer, ...) | 17 |
| Hooks (guards, format + lint on edit, quality gate, code review, skill suggestions) | 8 events |
| Project profiles | `website`, `dashboard` (Vite, Next.js or TanStack Start), `react` (any stack), `fullstack` (site + admin in one tree), `api` (a backend; detection knows .NET) |

## Install

```text
/plugin marketplace add aka964/wajiha-kit
/plugin install wajiha-kit@wajiha-kit
/wajiha-kit:setup
```

Restart Claude Code after setup. Requirements: `jq`, Node 20+, git. The guards need Claude Code 2.1.295 or later: earlier
versions let a call through when a guard times out or cannot start.

`/wajiha-kit:setup` asks what you are doing (new project, existing project, maintenance, refactor) and what kind of project it is,
detects the stack (package manager, framework, router, tests, linter, formatter, i18n, source folders), shows **one proposal**
and waits for your yes, then writes `CLAUDE.md`, `.claude/rules/`, `.claude/settings.json` and `.claude/wajiha-kit.json`,
adapted to what it found. A new project in an empty folder is built instead from verified foundations (dashboard, website, both in one project, or a .NET backend, alone or beside the frontend)
after five plain questions and your yes: the demo content is replaced with your pages and entities, and the checks must pass before it hands the project over.

**Updates don't always arrive by themselves.** Setup writes `autoUpdate: false` for the kit's marketplace, so updates are by hand unless you turn it on. Where it is on, Claude Code
updates plugins only in interactive sessions, and not at all where `DISABLE_AUTOUPDATER`, `DISABLE_UPDATES` or
`CLAUDE_CODE_DISABLE_NONESSENTIAL_TRAFFIC` is set (the Claude desktop app sets the first), unless
`FORCE_AUTOUPDATE_PLUGINS=1` is too. To update by hand, in the project's folder (both commands: the first alone refreshes
only the list), then restart Claude Code and run `/wajiha-kit:setup` again for template changes:

```bash
claude plugin marketplace update wajiha-kit && claude plugin update wajiha-kit@wajiha-kit
```

## What it enforces

- No commit, merge or push on protected branches; no force push, `--no-verify`, `reset --hard`; no PR opened by Claude (it prints the compare link).
- No requests to live hosts; no reading `.env*`; no edits to deploy config, lockfiles or generated files.
- After each edit: format and lint with the project's own tools, and a warning for `any`, unsafe casts and `@ts-ignore`.
- When Claude stops: typecheck and related tests (and the i18n validator) on the session's changes, committed or not, then one code
  review by `frontend-reviewer`.
- It names the skills that fit each prompt, in English or Arabic (standard, Iraqi, or English words in Arabic letters).

The guards are a guard rail, not a sandbox: they read shell commands the way the shell does, but not what a script file, a
package script or a program in another language does. Keep branch protection on.

## Working modes

`/wajiha-kit:mode <name>` turns one on: `maintenance`, `refactor`, `upgrade`, `freeze` for the project, `hotfix`,
`read-only`, `prototype` for this checkout. `status` shows what is on and what is enforced, `off` leaves it. A project in
the default mode (`existing`) or without a config gets no extra rule or refusal. The mode guard holds the edit tools; in
the shell it catches common forms only.

## Refactor mode

`/wajiha-kit:refactor-mode audit` measures a project against the standards, writes a phased plan, and `next` carries out one
phase at a time with behaviour frozen and the gate green in between. See [`examples/refactor-legacy`](examples/refactor-legacy).

## Where to look

| | |
| - | - |
| [`examples/`](examples) | 7 projects showing what setup produces on different stacks |
| [`plugins/wajiha-kit/README.md`](plugins/wajiha-kit/README.md) | the plugin in detail |
| [`docs/`](docs) | development guide, testing, template contract |
| [`CHANGELOG.md`](CHANGELOG.md) | what changed in each version |

Measured so far: on two small tasks in a Vite project, code written with the kit scored 90/90 on a nine-point rubric against
81/90 without it, at about 1.5 times the cost; at 1.14.0, 60 of the then 62 passed (average score 97.1%). The suite now has a total of 61 development evals; the four newest have not been run.
Small samples from one project: a direction, not proof.

Third-party skills and their licences: [`plugins/wajiha-kit/THIRD_PARTY_NOTICES.md`](plugins/wajiha-kit/THIRD_PARTY_NOTICES.md).
