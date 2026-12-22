# HTTP contract: status, errors, paging

A published contract is a promise: routes, field names, status codes, error codes, paging, permissions and events
change only when the task says so. The project's existing error shape, paging shape and casing (`project.md`) win
over the defaults here; a new project uses the defaults. The frontend builds its types from this contract (`openapi.md`).

## Status follows the outcome

Statuses are mapped in one place (a result or exception mapper), never picked ad hoc in an endpoint.

| Outcome | Status | Note |
| --- | --- | --- |
| Read one or a list | 200 | an empty list is 200 with an empty array |
| Created now | 201 | the record or its id, and a `Location` header |
| Accepted, finishes later | 202 | an operation id or a status resource |
| Changed or deleted, nothing to return | 204 | |
| Malformed or invalid input | 400 | with field errors; a project that already answers 422 keeps 422 |
| Not signed in | 401 | |
| Signed in, not allowed | 403 | no protected data in the body |
| Not found | 404 | also where existence must stay hidden, by one consistent policy |
| Duplicate, invalid transition | 409 | |
| The record changed since it was read | 412 | see "Concurrent edits" |
| Too large / wrong media type | 413 / 415 | |
| Rate limited / temporarily down | 429 / 503 | `Retry-After` when known |
| Unexpected | 500 | logged with the correlation id; no stack trace in the body |

- Never 200 with an error inside, 201 before the record exists, or 500 for an expected business failure.
- Whether "not yours" is 403 or a hidden 404 is a policy for the whole API, tested, never one endpoint's choice.

## One error shape

Every failure the application produces is a problem details body (RFC 9457, `application/problem+json`) with two
extensions: a stable `code`, and `errors` for field messages. Use the framework's own problem details support.

```json
{ "type": "https://example.test/problems/validation", "title": "Validation failed", "status": 400,
  "detail": "Page size must be from 1 to 100.", "code": "INVALID_PAGE_SIZE",
  "errors": { "pageSize": ["Must be from 1 to 100."] } }
```

- `code` is stable and documented: clients branch on it, never on `title` or `detail`.
- `detail` is safe to show a user and is in the request's language (`Accept-Language`) when the API is localized.
- `errors` maps a field to its messages. The key is the field's name exactly as the request body spells it, dotted for
  nested and array fields (`address.city`, `lines.0.quantity`), so a form can put each message on its input.
- Every response carries the request's correlation id in the `X-Correlation-Id` header, the same id as in the logs.
- Nothing internal in it: no SQL, host name, stack trace, credential or personal data.

## Lists

- One shared page request and one shared page result for every list endpoint; no per-endpoint copy.
- Default for a new project:

```text
GET /v1/suppliers?page=1&pageSize=10&sort=name,asc
{ "items": [], "total": 37, "page": 1, "pageSize": 10 }
```

- `page` starts at 1 and defaults to 1: the number the user sees is the number on the wire. `pageSize` defaults to 10
  and is from 1 to 100. An invalid value is 400 with a field error. Never clamp silently.
- `total` counts the rows the caller may see that match the filter, before paging. The client works out the page count.
- Filtering, visibility and sorting run in the query, before the count and the page. Count and fetch use the same
  filter. The default sort is deterministic and ends in a unique column; a sort on an unknown field is 400.
- A page past the end is 200 with an empty `items` and the same total.
- No loading a table and slicing it in memory.
- A very large or fast-changing list may use a cursor instead of a page number, once its order, the cursor's lifetime
  and the response shape are in the spec.

## Concurrent edits

- A record that two people can edit carries a version. The read returns it as an `ETag`; the update sends it back in
  `If-Match`; a stale version is 412 and changes nothing.
- No last-write-wins on a record a form edits, unless the requirement says so.
- A `POST` that a client may send twice (a payment, a booking) takes an `Idempotency-Key` (`integrations.md`).

## Naming

- Versioned, plural, kebab-case paths (`/v1/purchase-orders`).
- JSON fields are camelCase in a new project. One casing across the whole API, never two.
- `GET` reads with no side effect, `POST` creates or starts, `PUT` replaces, `PATCH` changes some fields.
- Times are ISO 8601 with an offset, UTC inside. An instant ends in `At`; a measure names its unit.

## What the kit's frontend relies on

A backend built beside one of the kit's frontends works with it unchanged when these hold. They are what the frontend's
API layer already does; breaking one is a contract change.

- **401 means "sign in again", 403 means "not allowed".** On 401 the client refreshes the session once and retries;
  on 403 it does neither. An expired or missing token is never 403, and a permission failure is never 401.
- **Field errors arrive in `errors`** on a 400 (or 422), keyed as above. A message with no field goes in `detail`.
- **A success message is optional.** A create, update or delete may return `message` in its body, in the request's
  language; the client shows it once. No message means the client shows its own.
- **A file response** sets `Content-Disposition` with the file name and exposes that header to the browser
  (`Access-Control-Expose-Headers`). A failure on a file endpoint is still a problem details body, not a file.
- **Sign-in** answers `{ accessToken, refreshToken, user: { id, username, name }, roles, permissions }` (the token names are
  ASP.NET Core Identity's; `expiresIn` and `tokenType` may come too). With the refresh token in an HttpOnly cookie,
  `refreshToken` is left out of every body.
- **The refresh endpoint** takes `{ refreshToken }` and no access token, answers `{ accessToken, refreshToken }`, and
  rotates the refresh token on every use. Sign-out takes `{ refreshToken }` and revokes it.
- **Cross-origin:** the allowed origins are listed by name, never `*` with credentials, and `X-Correlation-Id` is exposed.

## Before an endpoint is done

Implementation and spec agree on every success and failure status, every error code, the paging shape and the sort;
contract tests cover success, invalid input, not signed in, not allowed, not found, conflict and the page edges.
