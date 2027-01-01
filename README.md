# TrainLab

Training analytics for endurance athletes. Import the `.fit` files your Garmin
records, and TrainLab turns them into training load, fitness/fatigue/form curves,
aerobic decoupling, time in heart-rate zones and a privacy-safe heatmap of where
you train.

Built with **ASP.NET Core 10** as a modular monolith, **PostgreSQL + TimescaleDB +
PostGIS**, and a **React 19 + TypeScript** frontend.

![Dashboard](docs/screenshots/dashboard.png)

| Activity detail | Analytics | Heatmap |
|---|---|---|
| ![Activity](docs/screenshots/activity.png) | ![Analytics](docs/screenshots/analytics.png) | ![Heatmap](docs/screenshots/heatmap.png) |

## What it does

- **Import** up to 20 FIT files at once in the browser (or a whole Garmin export
  with the bulk import tool). Files are hashed, so the same file is never imported
  twice; parsing runs in a background worker with retries.
- **Activities**: list with sport filters; a detail page with heart rate and pace
  charts (downsampled on the server) and a route sketch.
- **Training load** per activity: normalized Banister TRIMP (one hour at threshold
  heart rate = 100), with an hrTSS fallback.
- **Performance management chart**: fitness (CTL, 42-day), fatigue (ATL, 7-day)
  and form (TSB), plus weekly load totals. Days follow the athlete's own time zone.
- **Aerobic decoupling** (Pa:HR) and **time in zones** (Friel LTHR zones), with
  zone sets that change over time (effective dates).
- **Automatic recalculation**: change your zones or heart-rate settings and your
  whole history is recalculated in the background.
- **Strava sync**: connect your account and new activities arrive automatically.
  Workouts already imported from a FIT file are recognised and skipped.
- **Training calendar**: plan structured workouts (warm-up, intervals with heart-rate,
  pace or power targets, cool-down, bricks); finished activities tick them off
  automatically, and missed ones are flagged.
- **Heatmap** of all routes, with 300 m trimmed from every start and finish so it
  never reveals where you live.

## Architecture

```
               React SPA (Vite)  ──►  /api  (ASP.NET Core minimal APIs, cookie auth)
                                         │
   ┌──────────┬──────────────┬───────────┼─────────────┬──────────┐
   │ Profile  │ Import/Strava│ Activities│  Analytics  │   Maps   │   modules
   │ users,   │ uploads,     │ activities│  load, PMC, │  routes, │
   │ zones    │ FIT parsing  │ + samples │  decoupling │  heatmap │
   └──────────┴──────┬───────┴─────┬─────┴──────┬──────┴────┬─────┘
                     │ ActivityParsed  ActivityStored        │
                     └────────► in-process events ◄──────────┘
                                         │
                  PostgreSQL 17: one schema per module, TimescaleDB, PostGIS
```

- Every module owns its own `DbContext` and database schema. There are no foreign
  keys between modules; they talk through contracts in `TrainLab.SharedKernel`:
  events (`ActivityParsed`, `ActivityStored`, `AthleteMetricsChanged`) and small
  read interfaces (`IAthleteMetricsProvider`, `IActivityHistory`).
- Heart-rate/speed/GPS samples live in a TimescaleDB hypertable; routes are PostGIS
  `LineString`s with a GiST index.
- The decisions behind this are written down as [ADRs](docs/adr/).

## Tech stack

| Area | Choices |
|---|---|
| Backend | .NET 10, ASP.NET Core minimal APIs, EF Core 10 (Npgsql, snake_case), ASP.NET Identity (cookie auth), FluentValidation, Garmin FIT SDK, Serilog + Seq, OpenAPI + Scalar |
| Database | PostgreSQL 17, TimescaleDB, PostGIS / NetTopologySuite |
| Frontend | React 19, TypeScript, Vite, Tailwind CSS v4 + daisyUI 5, TanStack Query, React Router 7, Leaflet; charts are hand-written SVG |
| Tests | xUnit, Shouldly, Testcontainers (real TimescaleDB in Docker), WebApplicationFactory; Vitest for the frontend |
| CI | GitHub Actions: format check, build and tests for the backend; lint, tests and build for the frontend; Dependabot |

## Running it locally

Requirements: .NET SDK 10, Node 22+, Docker.

```bash
docker compose up -d                      # PostgreSQL/TimescaleDB on :5433, Seq on :8082
dotnet run --project src/TrainLab.Api     # API on http://localhost:5222, migrations run at startup
cd web && npm install && npm run dev      # frontend on http://localhost:5173
```

Open http://localhost:5173, register, set your profile and zones, and import a
few FIT files. In development the API reference is at http://localhost:5222/scalar
and logs are in Seq at http://localhost:8082.

**Strava sync (optional):** create an API app at strava.com/settings/api with
callback domain `localhost`, then:

```bash
dotnet user-secrets set "Strava:ClientId" "<id>" --project src/TrainLab.Api
dotnet user-secrets set "Strava:ClientSecret" "<secret>" --project src/TrainLab.Api
```

and connect from the Settings page.

**Importing a whole Garmin export:**

```bash
export TRAINLAB_EMAIL=you@example.com
read -s TRAINLAB_PASSWORD && export TRAINLAB_PASSWORD
dotnet run --project src/TrainLab.Tools.BulkImport -- ~/path/to/fit-files
```

## Tests

```bash
dotnet test               # unit + integration tests (Docker must be running)
cd web && npm test        # frontend tests
```

Integration tests start a real TimescaleDB container and drive the API over HTTP,
including uploading golden FIT files and waiting for the background worker. The
golden files in `tests/TestData/fit` have their GPS moved far away from where they
were recorded.

## Project layout

```
src/
  TrainLab.Api                  host: DI, auth, endpoint mapping, migrations
  TrainLab.SharedKernel         cross-module contracts (events, read interfaces)
  TrainLab.Infrastructure       Postgres setup, file storage
  TrainLab.Modules.Profile      users, athlete profile, heart-rate zones
  TrainLab.Modules.Import       uploads, FIT parsing, import worker
  TrainLab.Modules.Activities   activities, samples, browsing endpoints
  TrainLab.Modules.Analytics    load, PMC, decoupling, zones, recalculation
  TrainLab.Modules.Maps         privacy-trimmed routes, heatmap
  TrainLab.Modules.Strava       Strava OAuth, rate-limited polling sync
  TrainLab.Modules.Planning     training plan, structured steps, completion matching
  TrainLab.Tools.BulkImport     console uploader for large exports
  TrainLab.Tools.FitAnonymizer  moves GPS in test files
tests/
  TrainLab.UnitTests            calculators, mappers, privacy rules
  TrainLab.IntegrationTests     API + database end to end
web/                            React frontend
docs/                           ADRs and a technical walkthrough
```

## Roadmap

- [x] Phase 1: import, activities, training load, PMC, decoupling, zones, heatmap
- [x] Strava sync (OAuth, polling, duplicate detection)
- [ ] Strava webhooks (needs the deployed app)
- [x] Training calendar with structured workouts (Phase 3a)
- [ ] AI coach: chat, plan proposals, adapting to feedback, Google Calendar (Phase 3b-3e, [design](docs/design/ai-coach.md))
- [ ] Power-based load for cycling, zone calibration from recent data
- [ ] Training planner
- [ ] Live dashboard from Bluetooth heart-rate and power sensors

## How it was built

The foundation, authentication, profile, zones and FIT import were built by me with
step-by-step guidance. The later modules (activities storage, analytics, maps, the
recalculation pipeline and most of the current frontend) were written with an AI
coding assistant and reviewed and tested by me. [docs/phase-1-walkthrough.md](docs/phase-1-walkthrough.md)
explains how all of it works and why.
