# OpenAPI: the contract both sides read

The spec is how a tester sees what an endpoint does and how the frontend gets its screens and types. A change in HTTP
behaviour and its spec ship in the same change.

## Where it lives

- The contract is one JSON file, OpenAPI 3.x, at `docs/api/openapi.json`. That is the path the kit's frontend reads.
- It is generated from the code, never typed by hand. Backend and frontend in one repository: the build or a script
  writes it to that path. Separate repositories: the backend commits it there and the frontend takes a copy.
- The committed file matches what the code produces now. One command or test regenerates it and fails when the two
  differ; that check runs before saying done. A project without the check gets one before its next endpoint.

## What goes where

| The requirement says | It appears in the spec as |
| --- | --- |
| what the endpoint does, who may call it, what state it needs | the operation's summary and a few testable lines of description |
| required input, defaults, ranges, allowed values | the schema itself: `required`, `default`, `minimum`, `maximum`, `minLength`, `maxLength`, `pattern`, `enum`, and an example |
| a success | its status, body schema, headers such as `Location`, and an example |
| a failure | its status, the stable error code, the shared error schema, and an example |
| paging, filtering, sorting | the query parameters and the shared page schema, with defaults and edges |
| who may call it | the operation's `security`, and the permission it needs in `x-permissions` |
| work that finishes later | 202, the status endpoint, and how completion is observed |

- A constraint lives in the schema, not only in prose: a reader sees the limit without opening the description.
- Reuse the shared error and page schemas. Never copy them into an operation.
- Document what the code really returns. No status the implementation cannot produce, no response the spec leaves out.
- Written for the consumer: no internal class names, no ticket text, nothing sensitive.

## A schema a frontend can build from

The kit's frontend turns the spec into forms, tables, filters, permissions and mock data. What it reads:

| In the spec | The frontend makes |
| --- | --- |
| `required`, lengths, `pattern`, `minimum`, `maximum` | the form's validation, the same limits the server enforces |
| `enum` | a select, a status badge, filter options |
| `format: date`, `date-time`, `boolean`, numbers | the matching field and column |
| `readOnly` (`id`, timestamps, audit fields) | a column or a detail, never a form input |
| a field ending in `Id` or a `$ref` to another resource | a picker over that resource |
| list query parameters other than page and sort | the filter bar |
| which of `POST`, `PUT`/`PATCH`, `DELETE` exist | which actions the screen offers |
| `security` and `x-permissions` | the permission each page and button checks |
| `example` values | the mock data it develops against |

So:

- Every operation has a stable, unique `operationId`. Renaming one is a contract change.
- A property that is always present is in `required`; otherwise every generated or hand-written type has it optional.
- `nullable` only where null is a real answer. Absent and null are not used for the same thing.
- An enum travels as names, not numbers, and each value means one thing.
- Server-set fields are `readOnly`. Write-only input such as a password is `writeOnly` and never comes back.
- Permission names follow one pattern across the API (default `<resource>:read`, `:create`, `:update`, `:delete`),
  written exactly as the token carries them.
- Request and response use separate schemas when they differ. No one schema with half its fields ignored on write.
- Examples are realistic and invented: no real person, company, host or id.

## What breaks a client

| Breaking: a new version or an agreed migration | Safe |
| --- | --- |
| removing or renaming a field, a path, a parameter or an `operationId` | a new optional field in a response |
| changing a type, a format or an enum value's meaning; removing an enum value | a new endpoint |
| a new required field or parameter in a request | a new optional request field or parameter with a default |
| a response field that was always present becoming optional or null | a tighter description, a new example |
| a different status or error `code` for the same outcome | a new error `code` for an outcome that had none |
| a stricter limit on input that used to be accepted | a looser limit on input |

A new enum value in a response is breaking for a client that switches on it: say so in the report.

## Order of work

1. List every endpoint and outcome the task touches, failures and edges included.
2. Update the annotations and the shared schemas.
3. Implement, with contract tests for each documented outcome.
4. Regenerate `docs/api/openapi.json`, run the drift check, and read the changed operations in the result.
   Not done means "not checked" in the report.

## The frontend follows the spec

- **One repository:** the same task updates what the frontend took from the spec: its types, services, validation,
  permissions and mocks for the changed operations. Then the frontend's own checks run.
- **Separate repositories:** the report lists what changed per operation, marked breaking or safe, in words the
  frontend team can act on without reading the backend code.
- A request from the frontend (`docs/backend-requests.md`) is answered in the spec first, then in code, and the item
  is updated when it ships.

## Don't

- No placeholder summary, no example that does not match its schema, no undocumented status.
- No hand edit of the generated file, and no spec committed without running the drift check.
