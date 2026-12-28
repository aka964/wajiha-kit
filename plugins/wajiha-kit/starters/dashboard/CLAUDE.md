# CLAUDE.md

An admin dashboard starter: signed-in staff list, filter, create, edit and delete
records behind permission checks. Arabic (RTL, the default) and English (LTR),
light and dark. Runs on in-browser mock data, so it works without a backend.

Stack: React 19 SPA on Vite, TypeScript (strict), TanStack Router (file routes,
typed search params), TanStack Query 5, TanStack Table 9, Zustand 5 (client
state only), axios, react-hook-form + zod 4, Base UI primitives, Tailwind CSS 4
(tokens generated from TypeScript), i18next, sonner, Sentry (optional).
Tests: Vitest + Testing Library + MSW, Playwright + axe. oxlint, oxfmt, husky +
lint-staged + commitlint. Package manager: **npm**. Node 22.18 or newer.

`STRUCTURE.md` (Arabic) explains every folder and why. `PERMISSIONS.md` lists who
sees and does what. Area rules live in `.claude/rules/` and load when you read or
edit a matching file.

## Hard rules

- Every file under `src/` is `.ts` / `.tsx`. No `any`, no `@ts-ignore`, no lint
  disable comments, no `as` to silence the compiler: use `unknown` and narrow
  (a type guard, `isOneOf`, or a zod schema). `typescript/consistent-type-assertions`
  enforces it; `as const` is fine. Off only for tests, `src/components/ui`,
  `src/lib/vendor` and `src/mocks/core.ts` (`readJson`), set in `oxlint.config.ts`.
- Files stay under 400 lines (tests under 600); lint fails above. Blank lines and
  comments do not count.
- `src/routeTree.gen.ts`, `src/style/theme.css` and `src/style/preset.css` are
  generated (`npm run routes`, `npm run tokens`). Never edit them.
- The URL owns a list's page, size, sort and filters; the Query cache owns server
  data. Neither is copied into `useState` or Zustand.
- Layer boundaries are a lint rule, not a habit: shared code (`components`,
  `hooks`, `lib`, `utils`, `constants`, `services`, `store`, `types`,
  `validations`, `guards`, `context`, `mocks`) never imports a feature, a layout
  or a route; a feature never imports another feature (except `features/fallback`)
  and never leaves its folder with a relative path. `npm run lint:probe` proves it.
- Only the API clients (`src/api`) toast API results, unwrap responses and handle 401. `axios` is imported only inside `src/api`.
  (`use-excel-export` also toasts a row-cap warning: that is a message about the export, not an API result.)
- Every route behind login has `requirePermission(PERMS.x.view)`; every action is
  gated with `useCan()` / `<Can>`. The backend still decides.
- A submit or a destructive action is single-flight with `useSingleFlight()` (a ref, not
  `mutation.isPending`, which is stale for the first milliseconds); delete asks to confirm and
  focus starts on Cancel. A delete never `removeQueries` a query a mounted component watches
  (`forgetQueries` in `src/lib`).
- No hardcoded user-facing strings: every string goes in both `ar` and `en`.
- Logical CSS only (`ms-`, `pe-`, `start-`, `text-start`); no hex colours in
  components; `text-primary-text` for text, `primary` is a fill.
- Tests never use `vi.mock` (modules are shared between files). The mock backend
  in `src/mocks` serves the browser, unit tests and Playwright.
- Public repo: no real company, client, host or person names in code, data or docs.

## Folder map

```text
src/
├── routes/           thin file routes: guard + validateSearch + loader + container
├── features/<group>/<entity>/   one folder per backend resource (the recipe below)
│   ├── auth/ dashboard/ fallback/   (fallback = shared error screens)
├── layout/           auth and dashboard shells (sidebar nav config, topbar)
├── components/       ui/ (primitives), table/ (DataTable), fields/, dialog/, filters/, shared/
├── hooks/            use-list-search, use-delete-dialog, use-list-export, use-excel-export ...
├── api/              privateApi / publicApi, interceptors, error parsing, token refresh
├── constants/        api.ts (endpoints), query-keys.ts (qk), permissions.ts (PERMS)
├── types/api/        backend contract types (DTOs); types/routes.ts (paths from the route tree)
├── lib/ utils/ store/ services/ guards/ validations/ context/ locales/ style/
├── mocks/            core.ts helpers, seed/, handlers/ (one per feature), index.ts
└── test/             setup, render, render-app (real route tree), MSW server, fixtures
e2e/                  Playwright specs; mockApi.backend() serves src/mocks
scripts/              tokens, icons, i18n validation, route generation, boundary probe
```

A feature (`suppliers/` is the reference: copy it):

```text
index.tsx                      list container: JSX + one useXListPage() call
hooks/use-list-page.ts         columns, dialog state, delete, export
hooks/filter/use-x-filters.ts  the route's search + useListSearch (page, sort, filters)
hooks/form/use-x-form-dialog.ts  dialog union (closed | create | edit(id)), form, 422 field errors
hooks/query/                   xListQueryOptions, xDetailQueryOptions, mutations
hooks/x-actions.ts             pure getXRowActions(row, { can, ... })
components/                    x-columns.tsx, x-filter-bar.tsx, dialog/x-form-dialog.tsx
services/x.service.ts          fetchX(params, { signal }), toXListQuery, create/update/delete
types/ validations/ utils/     types, search.ts + validations.ts, list-params.ts, export columns
locales/{ar,en}.json           one top-level camelCase namespace
```

## Add an entity (details and the exact lines: STRUCTURE.md)

Copy `src/features/dashboard/suppliers/` and rename it, then touch these 11 files
(`customers` as the example):

1. `src/types/api/customers.ts` (DTOs)
2. `src/constants/api.ts` (endpoints)
3. `src/constants/query-keys.ts` (`qk.customers`)
4. `src/constants/permissions.ts` (`PERMS.customer`)
5. `src/routes/_app/customers/index.tsx` (guard, `validateSearch`, loader)
6. `src/layout/dashboard/sidebar/config/nav-config.ts` (the `to` is checked against the route tree, so
   `typecheck` is red until `npm run fix` has generated the tree: expected). Put the item in a
   group (`products` for catalogue data, `warehouses` for sites; a new group needs its own `permission`
   and `nav.groups.<id>` in both locale files), with `permission: PERMS.customer.view` and an icon
   imported from `@/lib/icons` (it re-exports a curated Hugeicons list: add the icon there if it is missing)
7. `src/locales/ar.json` (`nav.customers`)
8. `src/locales/en.json` (`nav.customers`)
9. `PERMISSIONS.md` (a row; `route-guards.test.ts` fails without it)
10. `src/mocks/handlers/customers.ts` (+ `src/mocks/seed/customers.ts`: change the `makeId(0xe0, ...)` group to an unused
    number, or the ids collide with the suppliers' ids, and the `SUP-` code prefix, which the unit and e2e tests also use)
11. `src/mocks/index.ts` (register the handlers)

Then `npm run fix` (route tree, lint fix, format), `npx vitest run src/constants -u` (the
PERMS snapshot pins the list on purpose) and `npm run check`. Tests: copy
`e2e/suppliers.spec.ts` and `e2e/a11y-pages/suppliers.ts` (a11y pages are auto-discovered).

### After the rename: no supplier copy may stay

Renaming `supplier` to `customer` leaves the domain wording of the original. Reword it in the
copied locales (`ar` and `en`: titles, descriptions, hints, the search placeholder, messages, the
`nav` and `search.groups` entries you add), the mock handler's error messages and seed names, the
copied e2e spec (it hard-codes Arabic and English strings in its regexes) and the unit tests.
Nothing but this grep catches it (it also looks for the old domain's other words and the `SUP-` code
prefix); it must print nothing:

```sh
grep -rniE "supplier|مورد|receipt|landed|purchas|payment terms|on documents|مستند|سندات|المشتريات|supplies|sup-" src/features/dashboard/customers src/types/api/customers.ts src/routes/_app/customers src/mocks/handlers/customers.ts src/mocks/seed/customers.ts e2e/customers.spec.ts e2e/a11y-pages/customers.ts
```

### Fewer fields than the reference (name, phone, status instead of seven)

Deleting a field touches every place that names it (suppliers has 7 optional ones: `contactName`,
`email`, `taxNumber`, `address`, `notes`, `inUse` besides code, name, phone). Grep each removed name
(`grep -rn "taxNumber" src e2e`) and clear all of these:

1. `types/api/customers.ts` (response and request types) and `types/types.ts` (row and form types)
2. `validations/validations.ts` (schema, `default…Form`, `to…Payload`, `to…FormValues`, the field-name list
   for `applyApiFieldErrors`) and `validations/validations.test.ts`
3. `components/…-columns.tsx` (the cell and its `hideBelow`) and its test
4. `components/dialog/…-form-dialog.tsx` (the input) and `…-filter-bar.tsx` (a filter on it)
5. `utils/…-export-columns.ts` and its test (an Excel column per field)
6. `locales/{ar,en}.json` (`fields.*`, `columns.*`, the search placeholder `Search by code, name or phone`
   must name only fields that remain)
7. `…-test-utils.ts` (the fixture row) and `index.test.tsx`
8. `src/mocks/handlers/customers.ts` (`validate()`, the search that matches fields, sort keys) and
   `src/mocks/seed/customers.ts`
9. `e2e/customers.spec.ts` (inputs it fills and regexes it reads)

`inUse` (the "cannot delete: on documents" rule) is a field too: drop it from the actions test, the
`disabledReason` in `…-actions.ts`, the mock's 409 and the locale text, or keep it on purpose.

### The change log of a record

The edit dialog carries `<AuditLogButton entity={AUDIT_ENTITY.x} entityId={...} />` in `footerExtra` (a detail page: in its header). It shows only to who holds
`audit_log:read`. Copy it with the feature, or nobody can see what the API writes down.

### Two people editing one record

`detail` keeps the record's version (`src/api/versioned.ts`) and `update` sends it back as `If-Match`. On 412 the page reads the newer record, what the user typed stays, and the
next save goes through. Copy that with the feature; a mock handler answers with `versioned(...)` and checks `isStale(...)` (`src/mocks/core.ts`).

### Show the entity in search, notifications and the home page

Not part of the 11 files; do them when the entity should appear there (the demo's
`warehouses`, `suppliers`, `categories`, `units` do, and a new project must rename them).

- Search (the group key is the response key, for example `customers`). In `src/layout/dashboard/topbar/`: `types/types.ts` (`GlobalSearchGroup`),
  `utils/search-options.ts` (`SEARCH_GROUP_ORDER`), `hooks/use-global-search.ts` (the `switch` that navigates), `components/global-search.tsx` (icon map).
  Also `src/locales/{ar,en}.json` (`search.groups.<key>` and `search.placeholder`; this is the second place, after `nav.customers`, that names the entity in the global locale files) and `src/mocks/handlers/search.ts` (one `hits(...)` line).
  Tests: `utils/search-options.test.ts`, `components/global-search.test.tsx` (same topbar folder), `e2e/global-search.spec.ts`.
- Notifications: `src/mocks/seed/notifications.ts` (`entityType` and `entityId` of each row); in `src/layout/dashboard/topbar/`: `utils/notification-target.ts` (the `switch`)
  and `NotificationTarget` in `types/types.ts`. Tests: `utils/notification-target.test.ts`, `components/notifications-menu.test.tsx` (topbar folder), `e2e/notifications.spec.ts`.
- Home: `src/types/api/overview.ts` (`OverviewSummary` key, `ChangeResource`), `src/mocks/handlers/overview.ts` (`kpi(...)`),
  `src/mocks/seed/activity.ts` (a row per resource), `src/features/dashboard/home/components/home-kpi-grid.tsx` (a card),
  `home-recent-changes-table.tsx` (`RESOURCE_LINK`), `src/features/dashboard/home/hooks/home-access.ts` (the entity's read
  permission: Home shows a card or a change only to users who may read that resource), `src/features/dashboard/home/locales/{ar,en}.json`.
  Tests: `src/features/dashboard/home/index.test.tsx`, `e2e/home.spec.ts`, `e2e/fixtures/home.ts`.
- Audit log, only when the backend's audit knows the entity: `src/types/api/enums.ts` (`AuditEntity`),
  `src/constants/audit-entities.ts`, `auditLog.entities.*` in both locale files.

### An entity with no DELETE (the backend has none, or "delete" means cancel)

Copy `suppliers/` and take the delete out of these places, then run the checks:
`hooks/use-list-page.ts` (`useDeleteDialog`, `onDelete`, `deleteDialog`), `index.tsx` (the `ConfirmDialog` block),
`hooks/<x>-actions.ts` and its test (the `onDelete` dependency and the `delete` row action), `hooks/query/use-<x>-mutations.ts` (`useDelete<X>`),
`services/<x>.service.ts` (`delete<X>`), `src/constants/api.ts` (`remove`), `src/constants/permissions.ts` (the `delete` key of `PERMS.<x>`, then the
`PERMISSIONS.md` row and the snapshot), `src/mocks/handlers/<x>.ts` (`http.delete`), the feature locales (`delete.*`, `actions.deleteRow`, `messages.deleted`),
and the unit and e2e tests that click Delete. A soft delete ("cancel the appointment") is an update, not a delete: keep the `ConfirmDialog`
(focus starts on Cancel), call the update mutation with the status value, gate it with `PERMS.<x>.update` and word it "cancel" in both locale files.

### A picker over another entity (a lookup)

`src/hooks/lookups/` only holds the directory pickers (`use-directory-search.ts`, `GET /api/directory/search`): there is no shared picker for another entity,
and a feature never imports another feature. Add the same four pieces once, by copying the directory ones (`person-select-field.tsx` is the model for the field):

1. `src/services/lookups.service.ts`: `searchLookup(kind, q)` reads the other entity's list endpoint with `privateApi.get(endpoints.<x>.list, { params: { <the spec's search parameter>: q, size: 20, page: 0 }, silentError: true })`
   and maps each row to `{ id, label, description }`.
2. `src/constants/query-keys.ts`: `qk.lookups.search(kind, q)`.
3. `src/hooks/lookups/use-lookup-search.ts`: a copy of `use-directory-search.ts` calling `searchLookup`.
4. `src/components/fields/lookup-select-field.tsx`: a `Combobox` with `useDebouncedValue`, as in `person-select-field.tsx`; pass the saved record's name as `selectedLabel`
   so edit mode shows it before the options load.

The form stores the id.

### Dates and times

`TextField` has `type="date"` and `type="time"` (`components/fields/date-input.tsx`, `time-input.tsx`). There is no date-time field. A backend `format: date-time`
becomes two form fields (a date and a time), joined into one ISO string in the submit mapper and split in the edit mapper. `applyApiFieldErrors` maps
only fields with the same name, so map a 422 on the backend field to the form field by hand.

## Commands

```sh
npm run dev               # Vite on :3000, mock data on (any user and password)
npm run typecheck         # tsc --noEmit
npm run lint:check        # oxlint --deny-warnings (npm run lint fixes)
npm run lint:probe        # proves the layer-boundary rule fires (also in check)
npm run fmt:check         # oxfmt (npm run fmt writes)
npm run test              # vitest run + the isolated pass (resetModules files); one file: npx vitest run <path>
npm run test:e2e          # Playwright, 4 projects (ar/en x light/dark) + axe
npm run routes            # regenerate src/routeTree.gen.ts without Vite
npm run fix               # routes + lint fix + format
npm run tokens            # regenerate theme.css / preset.css from src/style/tokens
npm run i18n:validate     # same keys in ar and en
npm run check             # typecheck + lint + probe + format + test
npm run build             # last
```

Note: oxlint skips a folder that a parent `.gitignore` hides, so run `lint:check` from
inside your own repository.

## Conventions

- kebab-case files, `index.tsx` for every container, no barrels. A file lives in
  the deepest folder that contains every importer; move it to `src/` when a
  second feature needs it.
- Containers render, hooks think. Comments explain why, never what.
- Every async UI state handles loading, error and empty. API errors are toasted by
  the client; validation errors show under the field.
- Conventional commits (`fix(suppliers): ...`); never `--no-verify`.
