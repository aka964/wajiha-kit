# Done means shown

A backend task is done when each thing it was asked to do is implemented, checked and visible to whoever consumes it.

## Trivial or not

A change is **non-trivial** when it does any of these: adds or changes an endpoint or its contract; adds a migration
or changes a schema; touches messaging, a job or a call to another service; touches authentication, authorization or
personal data; or changes behaviour across more than one layer. Everything else (a rename inside one file, a comment,
a log line, a test for existing behaviour) is trivial.

| | Trivial | Non-trivial |
| --- | --- | --- |
| Plan first, then wait for a yes | no | yes |
| `backend-reviewer` before saying done | no | yes |
| Report | the short report of `scope.md` | the requirements table below, then the short report |

## Before code

- The requirements come from the source `project.md` names (a tracker, a spec, a document). With none, the user's
  message is the source. Read it there and list each point with its wording; a paraphrase from memory is not the source.
- The plan for a non-trivial change: the path traced from the entry point to the rule, the owners reused, what a
  client will see, the files, the tests, any migration, and the requirements table with every row "planned".
- Stop and ask for: a missing or conflicting business rule, a state transition nobody defined, a contract change
  nobody asked for. Never ask what the repository answers.
- For a bug, say whether the requirement makes it a defect, by design or a conflict, before fixing anything.

## The requirements table

| Requirement | Where it is implemented | How it was checked | Status |
| --- | --- | --- | --- |
| its id and wording | `path:line` or the endpoint | the test names or the command | Met / Partial / Not met / Not checked / N/A: why |

`Met` needs evidence that was run or read in this session. No evidence is `Not checked`, never `Met`.

## What runs by itself, and what does not

The kit's gate builds and runs the related tests when the work stops; take its result into the report as it is.
It does not run these, so run them and report each, or report it as not checked with the reason:

- tests that need something started first (a container runtime, a database, another service);
- the spec drift check (`openapi.md`) after any change to HTTP behaviour;
- the migration check (`data.md`) after any change to the model or a migration;
- the project's boundary check (`layers.md`) after a change that adds a project, a layer or a reference.

## By kind of change

| The change touches | Show |
| --- | --- |
| an endpoint or an event | the regenerated spec with examples, each status, breaking or safe for existing clients |
| a table or a migration | the up and the down, the result of the migration check, compatibility with the running version |
| another service or background work | the timeout, retry and duplicate behaviour, and a test of a failure path |
| a protected record or personal data | the access rule and a test that refuses the wrong caller |

## The review

- A non-trivial change goes to `backend-reviewer` before it is reported done: on the diff, or on the list of changed
  files when git is not to be used.
- Every blocker is fixed inside the approved plan and the review runs again. A fix that would go beyond the plan stops
  and asks. What remains (should-fix, nit) is listed in the report.

## The report

- A build, test or check is "passed" only if it ran here: the exact command and its result.
- Lead with the outcome, then the table, then what was not checked and why, every guess, and every deviation from
  these rules. Do not restate the request.
