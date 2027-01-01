# 0008. Training plan: structured steps as JSON, completion by matching activities

**Status:** Accepted

## Context
Phase 3 adds a training plan that the AI coach will build and adapt (see
[the design](../design/ai-coach.md)). The plan must work on its own (planned by hand), hold
structured workouts (warm-up, intervals with targets, cool-down, bricks), and know which
workouts were actually done.

## Decision
- A new **Planning** module (schema `planning`) owns `planned_workouts`. Coaching (Phase 3c)
  will only propose changes; Planning validates and applies them.
- **Steps are stored as `jsonb`** on the workout, not in a child table. A workout is always
  read and written as a whole, steps have a nested shape (repeats), and nothing queries
  individual steps. `planned_seconds` and `planned_meters` are computed from the steps on
  save, so the calendar can show totals without parsing JSON.
- **One set of rules** (`StepRules`) checks steps for every source: exactly one of seconds or
  meters, repeats 1-50 times and one level deep, at most 50 steps once repeats are counted
  out, at most 10 hours, targets in realistic ranges, a step sport only inside a multisport
  workout. The coach will hit the same rules.
- **A brick** is one workout with sport `Multisport` whose steps switch sport.
- **Completion is automatic**: on `ActivityStored`, the planned workout of that local day
  (athlete's time zone) with the same sport is marked completed and linked to the activity;
  a multisport plan takes any activity that day. It can't be set by hand.
- **"Missed" is derived**, not stored: a planned workout whose day has passed. So nothing has
  to run at midnight, and it's always consistent with "today" in the athlete's time zone.
- A rest day is its own sport (`Rest`) with intensity `Rest` and no steps.

## Consequences
- Simple queries for the calendar; changing the step format later means a JSON migration,
  which is acceptable while the app has one user.
- Matching is deliberately simple: two runs on one day with one planned run → the first
  activity wins; a run done a day late doesn't complete yesterday's plan. Both can be
  refined when the coach needs it (e.g. "move to the day it was done").
- The calendar groups activities by the browser's day, the plan uses the profile's time
  zone; they only differ when travelling.
