# 0004. Heart-rate based load: normalized TRIMP with an hrTSS fallback

**Status:** Accepted

## Context
Fitness, fatigue and form (the PMC) need one load number per activity. Power-based
TSS is the cycling standard, but most of the target data is running and swimming
with heart rate only. The number also has to be comparable across sports.

## Decision
- Primary: **Banister TRIMP** from heart-rate reserve, using resting and max heart
  rate from the profile, **normalized so one hour at threshold heart rate (LTHR)
  = 100**, which puts it on the same scale as TSS.
- Fallback: **hrTSS** from LTHR alone when resting or max heart rate is missing.
- No zones or heart rate: no load (shown as "set your zones"), rather than a guess.
- Gaps longer than 10 seconds count as 10 seconds, so a paused watch doesn't add load.
- PMC: CTL is a 42-day and ATL a 7-day exponentially weighted average; TSB is
  yesterday's CTL minus yesterday's ATL.
- Each activity stores which method was used.

## Consequences
- Works for every sport with a heart-rate strap or wrist sensor.
- Heart rate lags effort, so short intervals are underestimated compared with power.
- The TRIMP weighting uses the male coefficient (1.92) for now; the female
  coefficient (1.67) is a known gap.
- Power-based load for cycling is planned for a later phase.
