# 0005. Trim route starts and finishes before they leave the Maps module

**Status:** Accepted

## Context
Most runs and rides start and end at home. A heatmap or route shown in a portfolio,
a screenshot or a shared link would reveal the athlete's address.

## Decision
- When Maps stores a route, `RoutePrivacy` removes every point within **300 m of
  the start or the finish** and thins the rest to one point every 15 m. Only the
  trimmed route is stored in `maps.activity_routes`.
- The heatmap is built from those trimmed routes, aggregated into grid cells.
- Test FIT files in the repository have their GPS moved far from where they were
  recorded (`TrainLab.Tools.FitAnonymizer`), and private exports are never committed.

## Consequences
- The heatmap can be shown publicly without exposing a home address.
- Short activities can disappear from the map completely; that is intended.
- The raw samples in the Activities module still contain full GPS, so the
  activity detail route must stay visible to its owner only (it is behind auth
  and filtered by user).
- A fixed radius is simple but not perfect: someone who knows the area could still
  guess from where many routes meet. A per-user privacy zone is a possible upgrade.
