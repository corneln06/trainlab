# TrainLab Phase 1: activities, analytics and heatmap (walkthrough)

This document explains the second half of Phase 1: what was built, how the pieces
fit together, why it is built this way, and what an interviewer is likely to ask.

**Authorship.** Everything up to and including the Import page (foundation, auth,
profile, zones, storage, upload endpoint, FIT parser, import worker) was built by
Cornel with step-by-step guidance. The work described here (storing activities,
the Activities/Analytics/Maps modules, their tests and the new frontend pages) was
written by an AI coding assistant (Claude) on Cornel's request, in the existing
architecture and conventions, and then reviewed and verified by Cornel.

---

## 1. The big picture: one import, four modules

```
upload ──► Import module ──► ImportWorker parses the FIT file
                                  │
                                  │ publishes ActivityParsed (SharedKernel contract)
                                  ▼
                           Activities module: ActivityParsedHandler
                           saves Activity + ActivitySamples (TimescaleDB hypertable)
                                  │
                                  │ publishes ActivityStored (SharedKernel contract)
                     ┌────────────┴─────────────┐
                     ▼                          ▼
          Analytics: ActivityStoredHandler   Maps: ActivityStoredRouteHandler
          load, intensity, decoupling,       privacy-trimmed route as a
          time in zones (asks Profile        PostGIS LineString
          via IAthleteMetricsProvider)
```

**Rule kept throughout:** modules never read each other's tables. They talk through
(a) events whose types live in `TrainLab.SharedKernel/Contracts`, and (b) one read
interface, `IAthleteMetricsProvider`, defined in SharedKernel and implemented by
Profile. Ids from other modules (`UserId`, `RawFileId`, `ActivityId`) are plain
columns without foreign keys.

**Why events instead of direct calls?** Import doesn't know Activities exists; it
only announces "a file was parsed". New consumers (Analytics, Maps) were added
without touching Import or Activities' storing logic. The in-process publisher
runs handlers synchronously in the same DI scope, so it is simple to debug and
test. If the app ever needed it, the same contracts could go over a message broker.

**Failure rules:**
- If storing the activity fails, the import job ends as `Failed` (the job is only
  `Completed` once the activity is really saved).
- If Analytics or Maps fail, the error is logged but the import still succeeds:
  the activity is already saved, and a bug in a secondary feature must not lose
  the user's data. (`ActivityParsedHandler` wraps the `ActivityStored` publish in a try/catch.)
- Everything is idempotent: the unique index on `activities.raw_file_id` plus an
  existence check means a retried job can't create a duplicate; Analytics upserts;
  Maps skips routes it already has.

---

## 2. Activities module

### Storing (`Storing/`)
- **`ActivityParsed`** event (SharedKernel) carries `UserId`, `RawFileId` and the
  parsed file. `ParsedActivity` moved from Import to SharedKernel for that reason.
- **`ActivityMapper`** (pure, unit-tested) turns the parsed file into:
  - one `Activity`: one session keeps its sport; several sessions (brick) become
    `"Multisport"` with summed time/distance, max of max HR and a **time-weighted**
    average HR (a 2 h ride and a 20 min run must not count equally).
  - `ActivitySample`s: **one per timestamp**. Some devices write two records in the
    same second; the `(activity_id, time)` key would reject that, so the last record wins.
- **`ActivityParsedHandler`** checks idempotency, saves, then publishes `ActivityStored`.

### Tables
- `activities.activities`: unique index on `raw_file_id`, index on `(user_id, started_at)`
  for "my activities, newest first".
- `activities.activity_samples`: primary key `(activity_id, time)`, FK to activities
  with cascade delete, and a **TimescaleDB hypertable** partitioned by `time`.
  - Why a hypertable: samples are time-series (one row per second, thousands per
    activity). Timescale splits them into time chunks, so queries for one activity
    or a date range only touch the relevant chunks, and old chunks can be compressed later.
  - Constraint to remember: every unique index on a hypertable must include the
    partition column, which is why the key is `(activity_id, time)` and there is no `id`.
  - EF Core doesn't know hypertables, so the migration has one raw SQL line
    (`create_hypertable`) after the table is created.

### API (`Browsing/`)
| Endpoint | What it returns |
|---|---|
| `GET /api/activities?page&pageSize&sport` | paged summaries, newest first, total count |
| `GET /api/activities/{id}` | summary + sample count + has HR/GPS/power flags |
| `GET /api/activities/{id}/samples?maxPoints` | chart points, offset seconds from start |
| `GET /api/activities/{id}/route?maxPoints` | `[lat, lon]` pairs for the activity's own map |

- Another user's activity returns **404, not 403**, so ids can't be probed.
- **`Downsampler`** keeps at most N evenly spaced points (always first and last).
  A 3-hour ride has ~10,000 samples; a chart needs ~1,000. Doing it server-side
  keeps responses small.
- **Average speed uses timer time** (moving time), not elapsed time, so pauses
  don't make you look slower.

---

## 3. Analytics module

### Training load: normalized TRIMP (`Calculations/TrainingLoadCalculator.cs`)
Banister's TRIMP weights each minute by heart-rate reserve, exponentially:

```
x       = (HR − resting) / (max − resting)          (clamped 0..1)
TRIMP   = Σ Δt[min] · x · 0.64 · e^(1.92·x)
load    = TRIMP / TRIMP(60 min at LTHR) · 100
```

- **Why normalize:** raw TRIMP depends on the athlete's HR range. Dividing by
  "one hour at threshold" puts it on the TSS-like scale (100 = one hour at
  threshold) that the PMC time constants were designed for, and makes runs and
  rides comparable.
- **Fallback:** without resting/max HR but with LTHR, it uses an hrTSS-style
  formula, Σ (HR/LTHR)² per hour × 100. The method used is stored with the result.
- **No LTHR → no load** (shown in the UI as "set your zones").
- **Gaps** (auto-pause, lost strap) count at most 10 s, so a 10-minute pause
  doesn't count as 10 minutes at the last heart rate.
- Uses Banister's male coefficients (0.64, 1.92). Women's are 0.86, 1.67; a
  possible improvement, since the profile stores sex.

### Other numbers
- **Intensity factor** = average HR / LTHR.
- **Aerobic decoupling (Pa:HR)**, for ≥ 20 min of moving time: split the moving
  samples in two halves, efficiency factor EF = avg speed / avg HR per half,
  decoupling = (EF₁ − EF₂) / EF₁ · 100. Under ~5 % = good aerobic endurance.
- **Time in zones** uses the zone set effective on the activity's date (the same
  Friel LTHR zones as the Zones page), via `IAthleteMetricsProvider`.

### PMC (`Calculations/PmcCalculator.cs`)
```
CTL_t = CTL_{t−1} + (load_t − CTL_{t−1}) / 42     fitness
ATL_t = ATL_{t−1} + (load_t − ATL_{t−1}) / 7      fatigue
TSB_t = CTL_{t−1} − ATL_{t−1}                    form (yesterday's values)
```
- Computed on request from the daily load sums, **starting from the first ever
  load day** even if only 90 days are shown, because CTL needs its full history.
- Rest days count as load 0 (that's what makes fitness decay).
- Form uses yesterday's values: it describes how fresh you are going *into* today.

### Storage and API
- `analytics.activity_loads`: key `activity_id`, index `(user_id, date)`,
  zone names/seconds as Postgres arrays.
- `GET /api/analytics/activities/{id}`, `GET /api/analytics/pmc?days`,
  `GET /api/analytics/weekly?weeks` (Monday-based weeks).

### Day boundaries and recalculation (follow-up, written by the assistant)
- **Local days.** `LocalDates.ToLocalDate` converts the start time into the
  athlete's time zone from the profile (IANA id such as `Europe/Copenhagen`,
  UTC if the id is unknown). A run at 00:30 Copenhagen time counts for that day,
  not the UTC day before. "Today" in the PMC and weekly endpoints uses it too.
- **Recalculation.** `ActivityLoadCalculator` holds the maths that used to sit in
  `ActivityStoredHandler`; the handler now just calls it. Saving the profile or a
  zone set publishes `AthleteMetricsChanged`. `AthleteMetricsChangedHandler`
  puts the user on `RecalculationQueue` (a `Channel<Guid>` that ignores a user
  who is already waiting), and `LoadRecalculationWorker`, a `BackgroundService`,
  replays the user's activities through `IActivityHistory` (implemented by the
  Activities module, so Analytics never reads Activities' tables) and recalculates
  each one in its own DI scope. `POST /api/analytics/recalculate` queues it by
  hand; the Analytics page has a button for it.
- Why a queue and not "recalculate inside the request"? Years of history means
  thousands of activities; the PUT for the profile should answer immediately.
- If the import and the worker insert the same new row at once, the unique key
  makes one fail; the calculator clears its change tracker and retries as an update.

### Known limitations (good interview material)
- The queue lives in memory. A restart forgets queued users (they can press
  "Recalculate"). A durable version would be an outbox table.
- Recalculation runs for all of a user's activities, even if only the cycling
  zones changed. Filtering by sport and effective date would be cheaper.

---

## 4. Maps module (heatmap)

- **`RoutePrivacy`** drops every point within **300 m of the start or the end**
  (most runs start at home) and thins points to ≥ 15 m apart. Distances use the
  haversine formula. A short loop around home disappears completely.
- The trimmed route is stored as a **PostGIS `LineString`** (SRID 4326, x = lon,
  y = lat) with a GiST spatial index, ready for "routes in this map area" queries.
- **`HeatmapGrid`** bins points into ~55 m cells and returns `(lat, lon, count)`.
  Sending a few thousand weighted cells is much lighter than every GPS point.
- `GET /api/maps/heatmap?sport` is per user.

---

## 5. Frontend

| Page | What it does |
|---|---|
| Dashboard | fitness, form (with a plain-language reading), this week's time and load, 6-week PMC, recent activities |
| Activities | paged table with sport filter, pace for running / speed for cycling |
| Activity detail | stats, training effect card (load, intensity, decoupling, zone bar), HR / pace / elevation charts, route sketch |
| Analytics | PMC with 42/90/180/365-day ranges, today's CTL/ATL/TSB, weekly load bars |
| Heatmap | Leaflet + OpenStreetMap tiles, cells drawn as canvas circles |

- **Charts are hand-written SVG** (`components/charts/`) instead of a chart
  library: the needs are small (lines, bars), it keeps the bundle smaller, and
  the maths (`chartMath.ts`) is unit-tested. A `null` value lifts the pen, so gaps
  in HR or GPS show as gaps.
- Pace charts invert the y-axis (faster = higher) and hide points under 0.5 m/s
  (standing still would squash the scale).
- Heatmap intensity is **log-scaled**: a daily street has hundreds of points, a
  one-off route one; linear scaling would hide the one-offs.
- Tailwind only generates class names it can see written out, so dynamic classes
  (`text-${tone}`) are replaced by lookup tables (`toneTextClass`).
- Leaflet is used directly (not react-leaflet): the map is created once in a
  `useEffect`, and a second effect redraws the cell layer when data changes.

---

## 6. Tests added

**Unit (xUnit):** `ActivityMapperTests`, `DownsamplerTests`,
`TrainingLoadCalculatorTests` (1 h at LTHR = 100, 30 min = 50, fallback, gap rule),
`DecouplingAndZonesTests` (6.25 % worked example, zone boundaries),
`PmcCalculatorTests` (time constants, yesterday's form, convergence, history before
the window, Monday weeks), `RoutePrivacyTests` (haversine, trimming, thinning, grid).

**Integration (Testcontainers, real TimescaleDB):** `ActivityStorageTests`
(import → stored with samples; failed import stores nothing; idempotency),
`ActivityEndpointTests` (auth, paging, newest first, sport filter, detail/samples/route,
user isolation), `AnalyticsTests` (load with zones, no load without, PMC contains the
day, weekly, isolation), `HeatmapTests` (outdoor run appears, treadmill doesn't,
per user). Shared helpers: `Infrastructure/ImportTestHelpers.cs`.

**Frontend (Vitest):** `format.test.ts`, `chartMath.test.ts`,
`analyticsText.test.ts`, `heatmap.test.ts`.

---

## 7. Likely interview questions

- *Why a modular monolith instead of microservices?* One deployable, one database,
  simple transactions and debugging, but with enforced boundaries (schema per
  module, contracts in SharedKernel) so a module could be split out later.
- *How do modules communicate without coupling?* Events + one read interface,
  both defined in SharedKernel; no cross-module FKs.
- *What happens if a job is retried?* Unique `raw_file_id`, existence check,
  upserts: nothing is duplicated.
- *Why TimescaleDB?* Per-second time series; chunking by time; the PK must include time.
- *Explain TRIMP / CTL / ATL / TSB / decoupling.* See sections 3.
- *Why compute the PMC on request instead of storing it?* It's cheap (one row
  per day) and always consistent with the stored loads; storing it would need
  invalidation whenever a past activity is added.
- *What would you improve?* A durable recalculation queue, female TRIMP coefficients, bulk COPY for samples, a real heatmap layer (WebGL) for very large histories.

---

## Bulk import tool (follow-up, written by the assistant)

`src/TrainLab.Tools.BulkImport` is a small console app that uploads a whole
Garmin export folder through the public API, so every file goes through the same
checks as the browser upload (size, duplicate hash, background parsing).

- `FileBatcher` finds `*.fit` files recursively (oldest first), skips empty files
  and files over 20 MB, and splits them into batches of at most 20 files / 100 MB.
- It logs in with `POST /api/auth/login?useCookies=true`; the `HttpClient`'s
  `CookieContainer` keeps the auth cookie for the uploads.
- Credentials come from `TRAINLAB_EMAIL` / `TRAINLAB_PASSWORD` (never arguments,
  so they stay out of shell history); `TRAINLAB_URL` defaults to
  `http://localhost:5222`.
- It deliberately has no project references: it is a client of the API, and the
  two records it needs are declared locally.

```bash
export TRAINLAB_EMAIL=you@example.com
read -s TRAINLAB_PASSWORD && export TRAINLAB_PASSWORD
dotnet run --project src/TrainLab.Tools.BulkImport -- ~/Downloads/garmin-export
```

---

## Phase 2: Strava sync (written by the assistant)

See [ADR 0007](adr/0007-strava-sync.md) for the decisions. How the code fits together:

```
Settings page ── "Connect Strava" (plain link) ──► GET /api/strava/connect
   302 to strava.com/oauth/authorize?state=<encrypted user + nonce>   (+ nonce cookie, SameSite=Lax)
strava.com ──► GET /api/strava/callback?code&scope&state   (anonymous; user comes from the state)
   OAuthState.Validate → StravaClient.ExchangeCodeAsync → StravaTokenService.Store (encrypted)
   → StravaSyncQueue.Enqueue → 302 /settings?strava=connected

StravaSyncWorker (BackgroundService)
   every 30 min: enqueue all connected users
   loop: dequeue → StravaSyncService.SyncAsync(user)
       GET /athlete/activities?after=<SyncedUpTo>        (pages of 100, oldest first)
       per activity: already synced? manual? IActivityLookup says same workout? → record and skip
                     else GET /activities/{id}/streams → StravaActivityMapper → ActivityParsed
       SyncedUpTo saved after each activity (resumable)
       StravaRateLimit: reads X-ReadRateLimit-* headers, waits or stops early
```

- **`ActivitySource`** replaced the bare `RawFileId` on `ActivityParsed`. An activity now has
  `Source` ("FitFile"/"Strava"), a nullable `RawFileId` and an `ExternalId` (unique per user and
  source), so both kinds of import are idempotent.
- **`SameWorkout`** (Activities) is the duplicate rule; `ActivityLookup` exposes it to other
  modules as `IActivityLookup`, and `ActivityParsedHandler` applies it to every source.
- **Tests**: unit tests for the stream mapping, sport mapping, rate limit maths and OAuth state;
  an integration test runs the whole flow (connect, callback, sync with one new, one duplicate
  and one manual activity, encrypted tokens, disconnect) against `FakeStrava`, an
  `HttpMessageHandler` that answers like strava.com.

Interview questions to expect: why is the callback anonymous and how is it still safe (state +
nonce cookie); why check duplicates before downloading (rate limits); what happens on restart
mid-sync (resumes from `SyncedUpTo`); why not webhooks yet (no public URL); how would you scale
the queue (database job table or a broker).

---

## Phase 3a: training plan and calendar (written by the assistant)

Design: [docs/design/ai-coach.md](design/ai-coach.md); decisions: [ADR 0008](adr/0008-training-plan-model.md).

```
Calendar page ─ GET /api/planning/workouts?from&to   (+ GET /api/activities?from&to for unplanned ones)
              ─ POST / PUT /api/planning/workouts[/{id}]   → PlannedWorkoutRequestValidator + StepRules
              ─ POST /{id}/status (Skipped/Planned) · DELETE /{id}

ActivityStored ──► ActivityStoredPlanHandler
                   local day (AthleteDays, profile time zone) → PlanMatching.Pick → Completed + activity id
```

- `Steps/WorkoutStep.cs`: the step records and `StepJson` (enums stored as names, nulls left out).
- `Steps/StepRules.cs`: every rule in one place; error messages carry a path like
  `steps[1].steps[0]` so the UI can show exactly which step is wrong.
- `Steps/StepCalculator.cs`: totals with repeats counted out; the frontend's `planning/steps.ts`
  mirrors it, and both have tests with the same numbers.
- `Workouts/PlannedWorkoutDto`: status "Missed" is computed from "today" in the athlete's time zone.
- Frontend: `planning/` holds types, date helpers (dates as `yyyy-mm-dd` strings to avoid
  time zone bugs), the step editor (form-friendly drafts converted to API steps) and the dialog.

Interview questions to expect: why JSON instead of a steps table; why "missed" isn't stored;
what happens with two activities on a day with one planned workout; how you'd let the coach
change a workout safely (same validator, plus `UpdatedAt` to detect stale proposals).
