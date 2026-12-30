# 0003. Store per-second samples in a TimescaleDB hypertable

**Status:** Accepted

## Context
A FIT file records about one sample per second: time, heart rate, speed, position.
A one-hour run is ~3,600 rows; a few years of training is millions. Reads are
almost always "all samples of one activity, in time order".

## Decision
Keep samples in PostgreSQL, in `activities.activity_samples`, converted to a
**TimescaleDB hypertable** partitioned by time (30-day chunks), with the key
`(activity_id, time)`. Activity summaries stay in a normal table.

## Consequences
- Same database, same EF Core model and migrations; no extra service to run.
- Time partitioning keeps indexes small, and enables compression and retention
  policies later.
- The hypertable is created with raw SQL in the migration, so the integration tests
  run against the `timescaledb-ha` image instead of plain Postgres.
- EF Core inserts samples row by row in batches; for very large imports a binary
  `COPY` would be faster. Charts are downsampled on the server, so the browser never
  receives thousands of points.
