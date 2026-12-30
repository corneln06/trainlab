# 0006. Recalculate history in a background worker with an in-memory queue

**Status:** Accepted

## Context
Load and time in zones depend on the athlete's zones and heart rates at the time of
each activity. Athletes often import first and set zones later, and zones change
over a season. Before this decision, load was only calculated at import, so old
activities kept stale numbers or none at all.

## Decision
- Profile publishes `AthleteMetricsChanged` when the profile or a zone set is saved.
- Analytics puts the user on `RecalculationQueue`: an unbounded
  `Channel<Guid>` that ignores a user who is already waiting.
- `LoadRecalculationWorker` (a `BackgroundService`) replays the user's activities
  through `IActivityHistory` and recalculates each one with the same
  `ActivityLoadCalculator` used at import, in its own DI scope.
- `POST /api/analytics/recalculate` queues it manually; `GET` reports whether the
  user is still waiting.
- Activity days use the athlete's time zone (`LocalDates`), so recalculation also
  fixes days after a time zone change.

## Consequences
- Saving zones stays instant regardless of history size.
- One code path for new and recalculated activities; the upsert makes it idempotent.
- The queue is in memory: a restart forgets waiting users (they can press
  "Recalculate"), and it only works with a single API instance. A database-backed
  job table is the upgrade path for scaling out.
- Every change recalculates all of a user's activities, even if only cycling zones
  changed; filtering by sport and effective date would be cheaper.
- If the import and the worker insert the same row at once, the calculator catches
  the unique-key conflict and retries as an update.
