# 0002. Modules communicate through in-process events and read interfaces

**Status:** Accepted

## Context
One import touches four modules: Import parses the file, Activities stores it,
Analytics computes load, Maps builds the route. If Import called the others
directly, it would depend on all of them and grow with every new feature.

## Decision
- **Events** for "something happened": `ActivityParsed`, `ActivityStored`,
  `AthleteMetricsChanged`, defined in `TrainLab.SharedKernel`. A small
  `InProcessEventPublisher` resolves every `IEventHandler<T>` from DI and calls
  them in the same process.
- **Read interfaces** when a module needs another module's data:
  `IAthleteMetricsProvider` (Profile: heart rates, zones, time zone) and
  `IActivityHistory` (Activities: replay a user's activities).
- `ActivityStored` carries the samples, so Analytics and Maps never read the
  Activities tables.

## Consequences
- Adding a consumer (for example a future records module) means adding a handler;
  the publisher doesn't change.
- Handlers run in-process and synchronously. Downstream failures are logged
  instead of failing the import, so a bug in Maps can't lose an activity, but a
  failed handler is not retried automatically.
- There is no outbox: if the process dies between saving and publishing, the event
  is lost. Recalculation (ADR 0006) can rebuild derived data. A message broker or
  outbox table is the upgrade path if that becomes a problem.
