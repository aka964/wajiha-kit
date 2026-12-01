# Security on the server

The server is the only place access is enforced. These rules are defensive only. Logs, metrics and audit: `observability.md`.

## Access

- Authenticate at the boundary, then authorize this action on this record, with its owner or tenant, in the use case.
  A valid token is not access to every row.
- Deny by default: an endpoint with no declared rule is closed, not open. A sensitive field has its own read and
  write rule.
- Permissions are defined in one place, with the names the spec carries in `x-permissions` (`openapi.md`). No
  permission string typed inline in an endpoint.
- The caller's identity and tenant come from the verified token or session, never from the request body, a header the
  client sets or the URL.
- A list or search returns only what the caller may see, filtered in the query, so existence does not leak.
- Every endpoint that takes an id has a test for "another user's record" and, where there are tenants, another tenant's.

## Sessions and tokens

- The access token is short-lived. The refresh token is rotated on every use, expires, and is revoked on sign-out and
  on a password change; a reused old refresh token ends the session.
- Prefer the refresh token in an `HttpOnly`, `Secure`, `SameSite` cookie the script cannot read. The frontend asks
  for exactly this.
- A session kept in a cookie needs CSRF protection on every request that changes state.
- No token, session id or credential in a URL, a log or an error body.

## Passwords and sign-in

- Passwords are hashed with the framework's password hasher or a library made for it (Argon2, bcrypt, scrypt, PBKDF2).
  No fast hash, no home-made scheme, no reversible storage.
- Sign-in fails the same way and in the same time for an unknown user and a wrong password. Reset and sign-up do not
  reveal whether an account exists.
- Sign-in, reset, verification codes and other guessable endpoints are rate limited per account and per client.

## Input and cost

- A request binds to a type that holds only the fields the caller may set, never straight to an entity. The server
  sets the owner, the tenant, the role, the status and the audit fields itself.
- Shape, length, range and allowed values are checked at the boundary; business invariants again in the domain.
- Page size, body size and expensive queries are bounded. A sort or filter field comes from an allowed list.
- Every query is parameterized. No string-built SQL, no user input in a file path or a shell command.
- A URL the server fetches for a user is checked against an allowed list: no internal address, no redirect followed
  to one.

## Uploads

- The type is checked from the content, not the extension or the client's header. Size is limited before reading.
- The stored name is generated; the user's file name is kept as data only and never used as a path.
- Files live outside anything the web server executes or serves directly, and a download re-checks access.

## Browser-facing

- Cross-origin: the allowed origins are listed by name. Never `*` together with credentials.
- Error bodies carry nothing internal (`http-contract.md`). Detailed errors and API docs follow the environment's
  setting, not a hardcoded "on".

## Secrets and personal data

- No secret, key, token or connection string in source, config committed to the repo, a log or a URL.
- Return and store the least personal data the feature needs: a response is a chosen shape, never a serialized entity.
- Adding an integration means reviewing its scopes and what it is sent.

## Don't

- No access rule only in the frontend, no 200 with someone else's data, no error swallowed.
- No real personal data in a fixture, a seed or an example.
- No check turned off "for now": a disabled authorization, validation or TLS check is a finding, not a workaround.
