# Design: AI coach, training plan and calendar (Phase 3)

Status: **agreed** (30-31 Dec 2026). Phase 3a built (see ADR 0008); 3b next.
Author: written by the AI assistant (Claude) at Cornel's request, to be reviewed by Cornel.

## 1. Goal

A coach you can talk to. You tell it your goal, your week and how you feel; it builds a
training plan, puts it in a calendar, and keeps adjusting it based on what you actually did
and how hard it felt.

Decisions already made:

| Topic | Decision |
|---|---|
| Who changes the plan | The coach **proposes** changes; you accept or reject each proposal. It never edits the plan on its own. |
| Calendar | A **Calendar page in TrainLab**, plus **one-way sync to Google Calendar**. |
| AI | **Claude** through the Anthropic API. |
| Code | Written by the assistant, reviewed and tested by Cornel. |
| Workout detail | **Structured steps** (warm-up, intervals, cool-down with targets), see 4.1. |
| Feedback | RPE 1-10, overall feeling 1-5, sleep 1-5, soreness 1-5, free-text note. |
| Claude client | Own small typed `HttpClient` (like the Strava client), not the beta SDK. |
| Sports | Running, cycling, swimming and triathlon including bricks. |

Not in scope for Phase 3: structured workout export to the watch (Garmin Connect workouts),
nutrition, medical advice, multi-athlete / coach-of-many accounts.

## 2. What the user can do

1. **Plan by hand.** Add, edit, move and delete planned workouts on the Calendar page
   (works without any AI, and the coach builds on the same data).
2. **Finish a workout.** When an activity arrives (FIT upload or Strava), TrainLab matches
   it to that day's planned workout and marks it done. Planned workouts in the past without
   a match show as missed.
3. **Give feedback.** After a workout: how hard it felt (RPE 1-10) and how you feel overall.
4. **Talk to the coach.** "I want to run a half marathon on 12 April, I can train 4 days a
   week, Tuesdays are impossible." The coach reads your profile, zones, fitness (CTL/ATL/TSB)
   and history, asks follow-up questions, and proposes a plan.
5. **Review proposals.** A proposal lists the changes ("add 3 weeks of base", "move Thursday
   intervals to Saturday") with the coach's reasoning. Accept applies all of it; reject
   discards it. Nothing changes without your click.
6. **Adapting.** After a workout plus feedback, after a missed workout, and once a week, the
   coach reviews how things are going and may create a new proposal (and tells you in the chat).
7. **See it everywhere.** Accepted workouts appear in a "TrainLab" calendar in Google Calendar.

## 3. Architecture

Two new modules, following the existing rules (own schema, no cross-module tables, talk
through SharedKernel contracts):

```
            ┌──────────────── Coaching ─────────────────┐
 chat UI ──►│ conversations, messages, CoachAgent        │──► Anthropic Messages API
            │ tools (read data / create proposals)       │
            │ proposals (pending/accepted/rejected)      │
            └───────┬──────────────────────┬─────────────┘
       read: profile, PMC, activities,     │ accept → IPlanEditor.ApplyAsync(changes)
       plan, feedback (SharedKernel)       ▼
            ┌──────────────── Planning ─────────────────┐
 calendar ─►│ planned workouts, feedback, completion     │──► Google Calendar (one-way)
            │ matching (handles ActivityStored)          │
            └────────────────────────────────────────────┘
```

- **Planning** owns the plan: planned workouts, matching activities to them, workout
  feedback, and the Google Calendar sync. It works with no AI at all.
- **Coaching** owns conversations, the agent loop and proposals. It can only *read* other
  modules' data and *propose* plan changes; applying a proposal goes through Planning's
  `IPlanEditor`, which validates every change again.
- New SharedKernel contracts: `IPlanReader`, `IPlanEditor`, `ITrainingStatusProvider`
  (CTL/ATL/TSB and weekly load from Analytics), `IActivityHistory` (exists).

## 4. Data model (first version)

**planning.planned_workouts**: id, user_id, date (local day), sport, title, description,
intensity (`Recovery`, `Easy`, `Endurance`, `Tempo`, `Threshold`, `VO2Max`, `Race`, `Rest`),
steps (JSON, see 4.1), planned_seconds, planned_distance_m and planned_load (computed from the steps), status
(`Planned`, `Completed`, `Skipped`), completed_activity_id, source (`Manual`, `Coach`),
google_event_id, created_at, updated_at. "Missed" is derived: `Planned` and the day is past.

**planning.workout_feedback**: activity_id (key), user_id, rpe (1-10), feeling (1-5),
sleep (1-5), soreness (1-5), note (free text, max 1000 chars), created_at. All ratings
optional except RPE.

### 4.1 Structured steps

A planned workout has an ordered list of **steps**, stored as JSON in `planned_workouts.steps`
(the plan is always read and written as a whole workout, so a separate table adds nothing):

```jsonc
[
  { "kind": "WarmUp",   "duration": { "seconds": 900 },  "target": { "type": "HeartRateZone", "low": 1, "high": 2 } },
  { "kind": "Repeat",   "times": 6, "steps": [
      { "kind": "Work",     "duration": { "seconds": 240 }, "target": { "type": "HeartRateZone", "low": 4, "high": 4 } },
      { "kind": "Recovery", "duration": { "seconds": 120 }, "target": { "type": "HeartRateZone", "low": 1, "high": 1 } } ] },
  { "kind": "CoolDown", "duration": { "meters": 1000 },  "target": { "type": "None" } }
]
```

- `kind`: `WarmUp`, `Work`, `Recovery`, `Rest`, `CoolDown`, `Repeat` (only `Repeat` has
  `times` and child `steps`; nesting one level deep is enough).
- `duration`: exactly one of `seconds` or `meters` (swim sets are usually in meters).
- `target.type`: `None`, `HeartRateZone` (zone numbers of the athlete's zone set),
  `HeartRate` (bpm), `Pace` (seconds per km, or per 100 m for swimming), `Power` (W), `Rpe`.
- Planned duration, distance and load are **computed** from the steps (unknown pace for
  distance steps: estimated from the athlete's recent pace for that intensity).
- A step may carry its own `sport`. A **brick** is one planned workout with sport `Multisport`
  whose top-level steps switch sport (e.g. bike 60 min, then run 20 min); a transition is a
  `Rest` step. It matches a FIT multisport activity, or the separate Strava legs on that day.
- Validation in Planning: at most 50 steps after expanding repeats, `times` 1-50, positive
  durations, zone numbers that exist in the athlete's zone set, total duration ≤ 10 hours.

**coaching.goals**: id, user_id, description, event_date, sport, priority (A/B/C).

**coaching.conversations / coaching.messages**: messages store the role and the content
blocks as JSON, so the tool-use history can be replayed to the API.

**coaching.proposals**: id, user_id, conversation_id, reason (text), changes (JSON list of
add/update/remove planned workout), status (`Pending`, `Accepted`, `Rejected`, `Expired`),
created_at, decided_at. A proposal expires if the plan changed underneath it.

## 5. The coach agent

A hand-written loop over the Messages API (the documented pattern: send the tools and
messages, run each `tool_use`, send back `tool_result`, repeat while `stop_reason` is
`tool_use`), with a hard cap on rounds per message.

Tools (all scoped to the logged-in user by the server, never by the model):

| Tool | Kind | What it returns or does |
|---|---|---|
| `get_athlete_profile` | read | sports, max/resting HR, zones, time zone |
| `get_training_status` | read | CTL, ATL, TSB today, weekly load last 8 weeks |
| `get_recent_activities` | read | last N weeks: date, sport, duration, load, decoupling, feedback |
| `get_plan` | read | planned workouts in a date range with status |
| `get_goals` / `save_goal` | read / write | the athlete's goals (saving a goal is low risk) |
| `propose_plan_changes` | proposal | creates a Pending proposal; does **not** change the plan |

Safety rails are **code, not prompt**: `propose_plan_changes` is validated before the user
ever sees it, and rejected back to the model with the reason if it breaks a rule:
- weekly planned load may rise at most ~10 % week over week (and CTL ramp ≤ ~7/week),
- at least one rest day per week, no two `Threshold`/`VO2Max`/`Race` days in a row,
- no workouts in the past, no more than 2 workouts per day, dates within the next 16 weeks.

Other rules:
- Activity names, notes and feedback text are **untrusted** (they can come from Strava) and
  only ever travel inside `tool_result` blocks, never in the system prompt.
- Pain, illness or injury mentioned in chat or feedback: the coach suggests rest and seeing
  a professional; it does not diagnose. (System prompt rule plus a keyword check that adds a
  note.)
- Cost control: a per-user daily message limit, a cap on tokens per reply, and the last N
  messages plus a running summary instead of the full history.
- What is sent to Anthropic: training data, profile numbers, goals and chat text. Not the
  email address or GPS tracks. This is stated on the Coach page.

## 6. Adapting the plan

Triggers (all create at most one pending proposal at a time, through the same agent):
- an activity is matched **and** feedback is submitted,
- a planned workout becomes missed,
- a weekly review (Sunday evening, user's time zone).

Before calling the model, simple rules decide whether a review is worth it (e.g. RPE ≥ 2
points above what the intensity implies, TSB below -30, two missed workouts in a week), so
the model isn't called for every easy run that went as planned.

## 7. Google Calendar sync

- Google Cloud project with the Calendar API and an OAuth client (created by Cornel, like
  the Strava app). Scope **`calendar.app.created`**: the app can create its own secondary
  calendar and manage events in it, and cannot see or touch the user's other calendars.
- On connect: create a "TrainLab" calendar; store its id and the encrypted tokens.
- One-way: when planned workouts are added/changed/removed (also through accepted
  proposals), a background worker creates/updates/deletes the matching all-day event.
- Same OAuth safety as Strava (encrypted state + nonce cookie, encrypted tokens).

## 8. Phases

| Phase | Delivers | Done when |
|---|---|---|
| **3a Planner** | Planning module, planned workout CRUD, Calendar page (week view), matching activities, missed status | You can plan a week by hand and see finished workouts tick off |
| **3b Feedback** | RPE/feeling after a workout, shown on the activity and calendar | Feedback is stored and visible |
| **3c Coach chat** | Coaching module, Anthropic client, tool loop, goals, proposals with accept/reject, Coach page | You can chat and accept a generated plan |
| **3d Adapting** | Triggers, rules pre-check, weekly review | A hard workout with high RPE leads to a sensible proposal |
| **3e Google Calendar** | OAuth, TrainLab calendar, one-way sync | Accepted workouts appear in Google Calendar |

Each phase gets unit tests, integration tests (the Anthropic and Google APIs replaced by fake
HTTP handlers, as with Strava), an ADR and a section in the walkthrough.

## 9. Open questions

None blocking. To decide during 3c: the system prompt wording and how many past weeks the
coach sees by default (start with 8).
