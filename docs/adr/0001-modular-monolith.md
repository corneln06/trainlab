# 0001. One deployable app, split into modules

**Status:** Accepted

## Context
TrainLab has clearly separate areas: user profile and zones, file import, stored
activities, analytics and maps. It is built and run by one person, deployed as one
thing, and the data volume is one athlete's history. Microservices would add
network calls, deployment and distributed data problems with no benefit at this
size. A single project with no boundaries would let every feature read every table,
which becomes hard to change later.

## Decision
Build a **modular monolith**: one ASP.NET Core host (`TrainLab.Api`) and one
database, with each area in its own project (`TrainLab.Modules.*`).

- Each module has its own `DbContext`, its own Postgres schema (`profile`,
  `import`, `activities`, `analytics`, `maps`) and its own migrations.
- No foreign keys or queries across schemas. A module only knows other modules
  through contracts in `TrainLab.SharedKernel` (see ADR 0002).
- Modules don't reference each other's projects; the host wires them together.

## Consequences
- One process to run, debug and deploy; transactions inside a module stay simple.
- Boundaries are enforced by project references, so they are hard to break by accident.
- Some data is duplicated on purpose (Analytics keeps sport and start time of each
  activity), and cross-module consistency is eventual.
- If a module ever needs to scale separately, it can be extracted: its data and
  contracts are already separate.
