---
name: task
description: Start a new task on its own branch from origin/<defaultBranch>, implement, verify, then ask before commit/push. Use only for 'task', 'this is the task', 'new task', a ticket link (Jira, GitHub, Trello) or /task. Not for a plain component, form, hook, page or route. Never opens a PR.
argument-hint: "[ticket-url or task description]"
---

# Task

Values written `<name>` below (`<defaultBranch>`, `<devPort>`, `<githubRepo>`, `<liveHost>`, `<uatHost>`, …) are this project's: read them from `.claude/wajiha-kit.json` (`liveHosts[0]` for `<liveHost>`), else from `CLAUDE.md`.

The user's rules: every task gets its own branch from `origin/<defaultBranch>`;
ask before any commit or push; never open a PR; never merge; the co-author line follows the
project's `attribution` setting. Git details: `.claude/rules/git.md`. The bar:
`.claude/rules/quality-bar.md`.

## 1. Understand

- A ticket link is optional. If the user gives one, read it with the tracker
  tool that is connected (title, description, checklist, comments,
  attachments). If no tool can read it, ask the user to paste the text.
  Figma links in it are the spec (`figma-match` skill).
- Summarise the task back in 2–4 lines. If something decides the result and is
  unclear, ask one short question before touching code. Otherwise start.
- Large or multi-part task: write a todo list and keep it current.

## 2. Branch

1. `git status --short`. Changes from another task: stop and ask what to do
   with them; never carry them into the new branch.
2. `git fetch origin`
3. `git checkout -b <type>/<ticket>-<short-kebab-name> origin/<defaultBranch>`. Exception: when the current branch is a feature
   branch that already carries the project's setup commit and no other task's work (a branch prepared for this task), stay on it
   and say so; cutting from origin would drop the setup.
   - type: `fix`, `feat`, `ui`, `refactor`, `perf` (the commit type matches)
   - ticket: the ticket number when there is one, e.g. `fix/449-profile-pill`;
     otherwise just `<type>/<short-kebab-name>`
4. Depends on another unmerged branch? Say so and ask which base to use.

## 3. Implement

- Follow the matching skill (`create-component`, `create-form`, `create-hook`,
  `create-store`, `refactor`, `performance`, and the profile's `web-*` /
  `dash-*` skills) and the path rules that load with the files.
- Strings in every shipped language together. Tests with the change. Fix a
  pattern everywhere it occurs (`scope.md`: grep, fix each, prove none are left).
- **A backend project** (`profile` `api`): the order is domain, use case, data and migration, endpoint, tests, contract file, by "Add an entity" of
  `CLAUDE.md` where it has one. Send a plan first for anything that changes behaviour, a contract or data, and wait for the yes. A rule the ticket
  and the code do not establish is a question. A larger piece can go to the `backend-dev` agent, its tests to `test-engineer`.
- Missing or wrong backend behaviour in a frontend project: say so (and offer `backend-request`),
  don't fake it in the frontend.

## 4. Verify

Run the `verify` skill: typecheck, lint, tests, i18n (when locales changed),
e2e (when a flow, route or layout changed), build, with the real numbers. A backend has its own table there.
For a visible change also check the page on `http://localhost:<devPort>`
(`dev` skill) at phone and desktop width, in each of the project's languages and themes.
On a non-trivial change, spawn the `frontend-reviewer` agent (a backend: `backend-reviewer`, and `backend-security-reviewer` when access or personal data
changed; or the `review`
skill, which also starts a specialist when the diff touches security,
translations, SEO or accessibility) and fix what it finds.

## 5. Report and ask

A short report (`scope.md`: 3–6 lines, what changed for users, branch, files,
how it was verified, what was not checked). Then ask exactly: **"Commit and push to `<branch>`?"**
On yes (a bare "commit" counts), use the `commit-push` skill.

## 6. Ticket update (only when asked)

Draft a short, human comment on what changed for users (no AI mention), show
it, and post it / move the ticket only after the user's yes.
