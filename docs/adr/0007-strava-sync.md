# 0007. Strava sync: polling, streams as the data source, first copy wins

**Status:** Accepted

## Context
Copying FIT files off a watch is tedious, and most athletes already have every workout on
Strava (Garmin uploads there automatically). Constraints:

- The Strava API does not hand out the original FIT file; it gives a summary and "streams"
  (one array per kind of data: time, heart rate, speed, distance, altitude, position, power, cadence).
- Rate limits are per app: by default 100 read requests per 15 minutes and 1,000 per day.
- Webhooks need a public HTTPS URL; the app runs on a laptop for now.
- The same workout often exists twice: once as a FIT upload, once from Strava.

## Decision
- A new `Strava` module with its own schema: `connections` (one per user) and
  `synced_activities` (what happened to each Strava activity, so it is never downloaded twice).
- **OAuth 2** with scope `read,activity:read_all`. The `state` parameter is encrypted with
  ASP.NET Core Data Protection, expires after 10 minutes, and is tied to a nonce cookie, so
  a callback started in another browser is rejected. The callback is anonymous because the
  auth cookie is `SameSite=Strict` and isn't sent on Strava's cross-site redirect.
- **Tokens are encrypted at rest** with Data Protection and refreshed 5 minutes before expiry.
- **Streams become a `ParsedActivity`**, the same shape a FIT file produces, and are published
  as `ActivityParsed` with an `ActivitySource` of Strava. Activities, Analytics and Maps
  needed no Strava-specific code.
- **Polling**: a background worker queues every connected user every 30 minutes, and "Sync now"
  or a new connection queues one user. The first sync goes back one year.
- **First copy wins**: two recordings are the same workout if they start within 2 minutes, or
  overlap for at least half of the shorter one (this also catches a Strava bike leg inside a
  FIT multisport file). Strava checks this before downloading streams to save requests, and
  the Activities module checks it again before storing anything, whatever the source.
- **Rate limits**: usage headers are read after every call; the sync waits for the next
  15-minute window when it's almost used up and stops for the day when the daily budget is,
  keeping 5 requests free for interactive use.

## Consequences
- No FIT files needed; Strava activities get load, zones and heatmap like any other.
- Streams are lower fidelity than a FIT file (no laps, no device-specific fields), which is
  one reason the FIT copy is kept when both exist.
- Up to 30 minutes delay until webhooks are added (needs the deployed app's public URL;
  the `subscription` endpoint and an `aspect_type` handler are the next step).
- The sync queue is in memory, like recalculation (ADR 0006); the periodic timer re-queues
  everyone, so a restart only delays a sync.
- Data Protection keys must persist in production (database or a mounted volume), or stored
  tokens can't be decrypted after a restart and users must reconnect.
- Disconnecting revokes access and forgets the tokens but keeps imported activities. Strava's
  API agreement asks apps to delete Strava data when a user disconnects; a "delete my Strava
  activities" option is a known gap.
