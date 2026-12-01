# Domain design: valid behaviour obvious, invalid behaviour hard to write

Use this where objects carry state and rules. A DTO, a query row or a pure function does not need a class around it.

## State changes have names

- An entity changes through an operation that says what happens, not through assignments from outside and not
  through a broad `Update(...)` that resends every field.

```text
// no: the caller knows the rule, and the next caller will forget half of it
order.status = Cancelled
order.cancelledAt = now
order.cancelledBy = userId

// yes: the entity owns it
order.cancel(userId, now)     // refuses a shipped order, sets the three fields together, records OrderCancelled
```

- The operation checks the current state, rejects what is not allowed and changes the related fields together.
- State is private. A collection is exposed read-only, so no caller can go round an invariant.
- A transition the code and the requirements do not establish is never invented: stop and ask.
- What the ORM needs (an empty private constructor, private setters, a backing field) is fine. It never becomes a
  public setter or a public mutable collection.

## Aggregates

- A change to anything inside an aggregate goes through its root. No repository or query hands out a child to be
  changed on its own.
- One aggregate refers to another by id, not by a loaded object graph.
- One transaction changes one aggregate. A rule that spans two is coordinated by the use case, and by an event when
  they need not change together (`integrations.md`).

## Domain events

- The entity records that something happened; the application publishes it after the save succeeds.
- An entity never publishes, sends or calls out by itself. An event that leaves the service follows the outbox rule
  in `integrations.md`.

## Values and construction

- A concept with rules and no identity (money, a period, a normalized code) is an immutable value object, checked
  once when it is made. No loose group of primitives travelling through five methods.
- An object is valid from its constructor or factory. Nothing is created half-filled and repaired by setters.
- Optional means the absence is real in the business. No sentinel such as an empty id for "not set yet".
- Constructors do no I/O. Time comes from an injected clock, never from the system clock inside the domain.

## Abstractions earn their place

| What the code shows | Use |
| --- | --- |
| One branch, a few clear lines | a guard or a local conditional |
| Several variants with different rules or dependencies | a strategy, chosen in one place |
| External providers with different SDKs | an adapter behind a small port |
| Steps that must always run in one order | an explicit use case or a pipeline |
| Behaviour that differs only by stored data | configuration with validation, not a class per value |

- An interface exists for a boundary or a real alternative, not for every class.
- Compose small collaborators. Inherit only when the subtype can stand in for the parent everywhere; an override that
  throws "not supported" means the abstraction is wrong.
- No boolean parameter that changes what a method means. Name two operations.

## Don't

- No entity whose rules live in a controller or handler; no service that does everything.
- No HTTP, SQL, publish or external call inside a domain object.
- No complexity for a variant nobody has asked for.
