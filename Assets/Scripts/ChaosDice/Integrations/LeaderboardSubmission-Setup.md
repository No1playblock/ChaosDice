# Cloudflare score submission (ADR-0024)

The source checkout had no `ILeaderboardBackend`, `PlayFabBackend`, or server-run hook.
This adds their score-write slice only. `LeaderboardScreen` currently uses sample ranks;
this change does not implement live PlayFab rank reads or friends. Login, nickname and UI
remain unchanged.

## Endpoint

Set `endpoint` in `Assets/Resources/Backend/leaderboard_endpoint.json` before building.
It is intentionally empty until the Worker is deployed. Use its HTTPS base URL without
`/api/beginRun` or `/api/submitScore`; the adapter appends those paths. No secret, token,
or player identity belongs in this config. This follows the existing Resources JSON
configuration convention and does not load a ScriptableObject.

For local development, Editor/development builds permit loopback HTTP from `wrangler dev`.
Android localhost refers to the device: use an explicit `adb reverse` mapping or an HTTPS
development deployment. Production requires HTTPS. Redirects are disabled to avoid
forwarding the credential to another host.

## Lifecycle and credentials

GameLoopManager emits RankedRunStarted per StartRun, RankedRunFinished at GameOver with
all three score columns, and RankedRunAbandoned on returning to commander selection.
The runtime bootstrap composes the adapter without changing scenes or prefabs.

SDK `UnitySDK-2.242.260805` does not retain login EntityToken expiration in its static
context. Instead of reusing an unverified cached token, the adapter exchanges the signed-in
session through PlayFabAuthenticationAPI.GetEntityToken for every operation. A separate
request context carries only the client session ticket **to PlayFab**, selecting SDK
AuthType.LoginSession. The result must be a nonempty, unexpired title_player_account token.
Only this returned token is sent to the Worker, in X-EntityToken; no ticket or player ID
is sent in its JSON. Token acquisition and Worker calls have separate 15-second real-time
deadlines. Credentials and response bodies are never logged or persisted.

Run IDs and scores remain in memory. GameOver while beginRun is pending waits for its
anchor. New runs, cancellation and account changes invalidate older responses. Only
accepted:true is success; accepted:false, malformed responses, 401, other 4xx, 5xx,
offline and timeout are separate results. LastScore/LastResult remain available on the
adapter for diagnostics or an explicit retry policy. 503 validation_unavailable retains
the anchor. No automatic retry loop is installed. Another run clears the old anchor;
failed scores are not persisted across application restart.

## Verification / rollout gate

LeaderboardSubmissionTests uses fake token and HTTP dependencies. Actual Android sign-in,
expired-token, replay and PlayFab store checks require a deployed Worker and test account.
Do not enable production until K/T is regenerated and independently verified against
ChaosDiceTypes, WaveProgressionBalance, Balance/wave_progression.json, and EnemyPrefabProfile
on the four Resources/Combat/EnemyView_* prefabs. The existing table covers scores only
through W60 and already differs from current early waves. Do not extrapolate that table
or impose a new gameplay cap.
