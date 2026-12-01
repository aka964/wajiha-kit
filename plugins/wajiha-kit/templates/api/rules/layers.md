# Layers: one path from the entry point to the rule

The layout below is the default. A project with its own layering (`project.md`) keeps it; the split of
responsibilities is what is fixed, not the folder names.

| Layer | Holds | Never holds |
| --- | --- | --- |
| API (endpoints, controllers, consumers, jobs' entry) | routing, binding, the auth declaration, mapping a result to the transport | a business decision, a query, a provider call |
| Application (use cases, handlers) | one operation from start to end: load, check access to this record, call the domain, save, call ports | HTTP types, a rule an entity already enforces |
| Domain | business words, invariants, valid state changes, value objects | controllers, the database, network clients, the DI container |
| Infrastructure | persistence, messaging, storage, external clients: the implementations of the ports | a business policy for one request |

Dependencies point inward only: API → Application → Domain, Infrastructure → Application. The domain references nothing.

- A small service may keep these as folders in one project, or as vertical slices (one folder per feature). The split
  of responsibilities still holds inside each slice; four projects are not required for five endpoints.
- Where the project has a boundary check (an architecture test, an analyzer, project references), it stays green and
  a new layer or project is added to it. A boundary that is only written down gets broken.

## Entry points stay thin

- An endpoint binds the input, calls one use case and maps its result. Nothing else.
- No private helper in a controller that validates, authorizes, queries or changes an entity. When two entry points
  need the same behaviour it gets one named owner in the layer it belongs to.
- An HTTP endpoint, a message consumer and a background job that do the same thing call the same use case.

## Reads and writes

- A write goes through the domain: load the entity, call its operation, save.
- A read may go straight from the store to the response shape (a projection or a read model). It does not load whole
  entities to show a list, and it never changes state.
- Separate commands and queries, a mediator or a result type are the project's choice, not a requirement: follow what
  the project uses and do not bring one into a project that has none.

## What crosses a boundary

- Pass the ids and values the operation needs. Never the HTTP context, a controller, the service provider, a whole
  request object or the unit of work so that a lower layer can dig one thing out of it.
- Collaborators come through the constructor as focused interfaces named for what the caller needs (a clock, a
  repository, a storage port). No service locator, no static mutable state, no client built inside a use case.
- A project reports expected failures one way: typed results, or domain exceptions translated in one central place.
  Use the one it has and never mix the two. An infrastructure exception does not reach the caller as is.

## One owner per rule

- Before writing a validator, guard or helper, search for the one that exists and call it.
- A limit or a configuration value has one name and one definition; every place that enforces it reads that one.
- No catch-all `Utils` or `Helpers`: a helper has a narrow name and a narrow contract.

## Don't

- No business rule in an endpoint, no query in an endpoint, no HTTP type below the API layer.
- No strategy, generic base service or extra layer without a variation that exists today.
