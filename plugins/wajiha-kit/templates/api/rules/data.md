# Data: writes that hold, reads that scale

Applies to a change that stores, changes or queries data. Calls to other systems and messaging: `integrations.md`.

## Writes

- A transaction wraps the smallest set of writes that must succeed together. It is never open across a network call.
- Integrity the database can express (unique, foreign key, check, not null) is enforced there as well as in code.
- A record a user edits carries a version column. An update with a stale version changes nothing and is reported as
  a conflict (the 412 of `http-contract.md`).
- A counter, a stock level, a booking slot: the database decides who wins, with a unique constraint, an atomic update
  or a lock. Never read, check in code, then write.

## Queries

- A list selects the columns it shows. It does not load whole entities with their relations to fill a table.
- No query per row: what a list needs from a related table comes in the same query or one batched query.
- Filtering, sorting and paging happen in the database, never in memory after loading.
- A column a list filters or sorts on has an index, added in the same change as the filter.
- A read does not track or change entities; a query never has a side effect.

## Deleting

- Soft or hard delete is one decision for the project (`project.md`), not a choice per table.
- With soft delete, a deleted row is out of every query by default, counts and unique checks included. Reading it
  takes an explicit, named query.
- Deleting a parent says what happens to its children: refused, cascaded or detached. Never left to chance.

## Migrations

- A migration has an up and a down and is written the way the project writes them (`project.md`).
- A migration that has been applied anywhere is never edited or removed: a new one corrects it.
- The project's migration check runs before saying done, and the report gives its result.
- A change to a live schema goes in steps: add, deploy, backfill, verify, then remove. The old and the new version
  of the app both work during the rollout.
- A backfill can stop and resume, and reports its progress. No backfill unless the task asks for one.

## Test and seed data

- Invented only: no real person, company, phone number, host or id, and nothing copied from a real database.
- A migration, a seed or a test never runs against a live database. Tests use their own database, created for the run.

## Decide these before coding

| If this happens | The change says |
| --- | --- |
| two requests change the same record at once | which one wins and what the other is told |
| the deploy is rolled back after the migration | which versions can read and write the schema |
| a batch or backfill stops halfway | where it resumes and how the result is checked |

## Don't

- No retry wrapped round a real bug, no wider catch to make an error go away.
- No swallowed failure, no success returned after half the work.
- No raw SQL built from input; every query is parameterized.
