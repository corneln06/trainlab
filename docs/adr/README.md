# Architecture decision records

Short records of the decisions that shape TrainLab: the context, what was decided,
and what it costs. Format: Michael Nygard's ADR template.

| # | Decision | Status |
|---|---|---|
| [0001](0001-modular-monolith.md) | One deployable app, split into modules with their own schemas | Accepted |
| [0002](0002-in-process-events.md) | Modules communicate through in-process events and read interfaces | Accepted |
| [0003](0003-timescaledb-for-samples.md) | Store per-second samples in a TimescaleDB hypertable | Accepted |
| [0004](0004-training-load-model.md) | Heart-rate based load: normalized TRIMP with an hrTSS fallback | Accepted |
| [0005](0005-route-privacy.md) | Trim route starts and finishes before they leave the Maps module | Accepted |
| [0006](0006-background-recalculation.md) | Recalculate history in a background worker with an in-memory queue | Accepted |
| [0007](0007-strava-sync.md) | Strava sync: polling, streams as the data source, first copy wins | Accepted |
| [0008](0008-training-plan-model.md) | Training plan: structured steps as JSON, completion by matching activities | Accepted |
