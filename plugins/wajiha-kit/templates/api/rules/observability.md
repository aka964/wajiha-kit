# Observability: a failure someone can find and act on

Use the project's own logging, tracing, metrics and audit setup. Scale this to the change: a new field needs none of it.

## Logs

- Structured, with a stable operation name, the outcome and the correlation id of `http-contract.md`.
- One log per failure, at the place that handles it. Not one per layer on the way up.
- Levels mean something: an expected business refusal is not an error; an error is something a person should look at.
- Never a secret, a token, a password, a full request or response body, or personal data the policy does not allow.

## Traces and metrics

- The trace context travels across service calls and into background work.
- A span marks a boundary worth seeing (a remote call, a query batch, a job), not every method.
- Measure what someone would act on: rate, latency, errors, queue lag, retries, dead letters, a business failure count.
- Labels stay bounded: no user id, record id or free text as a label.
- An alert has an owner and a response, or it is not added.

## Audit

- An audit event is a record of a business or security action, not a diagnostic log: who, what, on which record, the
  result and when.
- It goes through the project's audit mechanism, in the same transaction as the change when it must not be lost.
- Its fields are a published contract (`http-contract.md`): not renamed or dropped by a refactor.
- Audit records are never edited or deleted by application code.

## Health

- A liveness check says the process runs; a readiness check says it can serve (its database and required services
  answer). Neither returns internal details to an anonymous caller.

## Show

| The change adds | The report shows |
| --- | --- |
| a remote call or a background job | the log and trace it leaves on failure, the metric, and what an operator does |
| a security- or business-significant action | the audit event and a test that it is written |
| a sensitive field | a test or a check that logs and responses do not carry it |

## Don't

- No log added to hide a missing error path. No `catch` that only logs and carries on as if it had worked.
