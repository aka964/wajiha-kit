# Integrations: say what happens when the other side fails

Applies to a change that calls another service, publishes or consumes a message, or runs work later. A plain CRUD
endpoint needs none of this. Choose the smallest mechanism that keeps the behaviour correct.

## Calls to other systems

- Every remote call has a timeout and a decision per failure: retry, give up, or report.
- Retry only what can recover, a bounded number of times, with a backoff, inside the caller's deadline.
- The provider sits behind a small port the use case owns; its SDK types do not travel into the application.
- No database transaction is open while the call is in flight (`data.md`).

## Repeats

- A write that may be retried is safe to repeat: an idempotency key or a naturally repeatable operation.
- An HTTP `POST` a client may send twice takes an `Idempotency-Key`. The key's scope, its lifetime and the answer to
  a repeat (the first result, not a second action) are in the spec.
- A consumer handles the same message twice without doing the work twice, and says what it does with one that
  arrives out of order.

## Messages and events

- When a database change and a message must agree, write both in one transaction (an outbox or the project's
  equivalent) and publish afterwards. This is for that case, not a table every endpoint needs.
- An event's name and fields are a published contract, like a route: changed only when the task says so.
- Work across services has a named state machine and a way back: compensation or reconciliation. No pretended
  distributed transaction.

## Queues and jobs

- A queue has a bound, a poison-message path and a way for a person to retry a failed job safely.
- A job can be run twice and can be stopped halfway without corrupting anything.
- A scheduled job says what happens when a run is still going at the next tick.

## Decide these before coding

| If this happens | The change says |
| --- | --- |
| the request times out after the other side wrote | how the caller learns the outcome, and whether a retry is safe |
| the commit succeeds and the publish fails | how the message is recovered |
| a message arrives twice or out of order | how it is deduplicated and which order rule holds |
| the other service is down for an hour | what the user sees, what queues up and how it drains |

## Show

- A test or a documented run of at least one failure path the change touches: a timeout, a duplicate or a restart.
- Where the mechanism exists, a number someone can act on: failed jobs, retries, the backlog and the age of its
  oldest item.

## Don't

- No retry wrapped round a real bug. No call without a timeout.
- No event published outside the transaction that made it true.
