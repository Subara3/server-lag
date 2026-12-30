# Task 3: audience screen

## Implementation

- `Assets/Scripts/AudienceState.cs`: `AudienceState.Build` makes a serializable snapshot from the leaderboard and supplied values. It sorts a copy with `Leaderboard.Compare`, selects the next unbeaten run from all of today's records, and limits the displayed table to eight. `AudienceRow` contains the displayed row and highlight.
- `Assets/Scripts/Game.cs`: `UpdateAudience` builds the snapshot at most five times per second, sends changed WebGL snapshots and a one-second heartbeat, and redraws an active Windows screen only when the snapshot changes. A Windows player without an audience screen does not build snapshots. `OpenAudienceScreen` opens it on F3 on the title screen or from the booth setting. The last real run is retained through the demo and cleared at the next real start. On startup the most recently numbered saved record is used if it is still in the leaderboard.
- `Assets/Scripts/GameShow.cs`: `LateUpdate` updates the audience after the game state has advanced. `Hud.cs` briefly shows a no-monitor note after F3 if needed.
- `Assets/Scripts/AudienceScreen.cs`: `Create` activates display 1, `CreateOffscreen` makes the 1920 × 1080 UI texture, and `Draw` renders the state and restores the previous `_PingUiScale` and render target. A separate camera displays the texture with black letterboxing when needed. `OnDestroy` releases the created resources.
- `Assets/Plugins/WebGL/PingGameAudience.jslib`: `PingGameAudienceSend` broadcasts JSON locally and tolerates missing or unavailable BroadcastChannel support.
- `Assets/WebGLTemplates/Booth/audience.html`: the standalone, offline audience page renders received text with `textContent`, retains the last table when messages stop, and provides its own fullscreen control. `index.html` opens one named audience window and hides its button on touch devices.
- `BoothConfig.cs` and `Assets/StreamingAssets/booth.json` add the default-off `audienceScreen` option. `docs/BOOTH.md` describes both ways to open the display and their limitations. New Unity assets have accompanying `.meta` files.

## Decisions

- Ties are not considered beaten: the comparison must be strictly better, including the existing crash-count tie-breaker. Runs outside the displayed top eight can still be the next target.
- The live ping is the current stage; the target comparison uses the cleared ping and last delivery time. A result uses the recorded cleared ping. Seconds left are rounded up and the drink percentage is clamped.
- The displayed rank denominator is the number of records for today in the existing local leaderboard. Existing leaderboard retention and persistence are unchanged; a run outside the visible eight has no visible row to highlight.
- During the existing end-of-run delay, the snapshot remains in playing mode until the game records the result. Demo play is idle for this display, including when it follows a real result. A pause is sent even while no one is playing.
- BroadcastChannel needs the same origin and browser profile. If it is unavailable the game continues and the audience page remains waiting; no external service is used.
- The temporary MSBuild targets file used to include new files omitted from Unity's generated project files was removed after compilation; no generated project file was edited. Development logs were not changed because the task explicitly excludes them.

## Tests added

These tests were compiled, not executed:

### Edit Mode: `AudienceTests.cs`

- `観客画面は設定がなければ無効で明示すれば有効`: default-off configuration and explicit true/false.
- `次に超える相手は途中の一番下の未達成者`: next unbeaten middle entry and live fields.
- `一位だけが残れば一位を示し全員を超えれば新記録`: top target and new-best cases.
- `記録がなければ最初の回`: empty-day message and empty table.
- `別の日の記録は今日の回数にも相手にも入らない`: other days are excluded.
- `同じpingは速さと衝突回数で超えたか決まる`: time, crashes, and equality tie-breaks.
- `表示外の記録も相手に含め順位表は元の順序を変えずに並べる`: all records are considered, eight rows are sorted, and the source order is preserved.
- `お手本と題名は数値と相手を見せない`: idle/demo snapshots omit live fields.
- `直前の記録だけを次の回まで強調する`: the last row is marked, including an equivalent saved record, and the next run clears it.
- `結果は途中の値でなく最後の記録を使う`: result fields come from the finished record.
- `結果の記録がまだなければ値を作らない`: a missing record does not invent result numbers.
- `飲み物と残り時間は範囲に収める`: drink and time bounds.
- `記号を含む名前と状態はjsonの往復で残る`: JSON round trip, including `<` and a quote in a name.

### Play Mode: `GrayBoxPlayTests.cs`

- `観客画面は題名から本番と結果に追いつく`: title, live delivery, result, rank, and highlight follow a real run.
- `観客画面のお手本は無人のまま直前の結果を残す`: demo has no live numbers or target and preserves the last highlight.
- `観客画面の描画はプレイヤー画面の尺度を変えない`: an offscreen render restores the player's global UI scale and uses the requested texture dimensions.

## Verification and outstanding checks

- Used .NET MSBuild with Unity's bundled reference assemblies and a temporary targets file to compile the game, Edit Mode test assembly, and Play Mode test assembly. Also compiled the game separately with `UNITY_WEBGL` and `UNITY_STANDALONE_WIN` defined, each with `UNITY_EDITOR` absent. This is a C# compile check, not a Unity build; the first attempt reported assembly-version conflict warnings for `System.Memory` and `System.Buffers`. `git diff --check` reported no whitespace errors.
- Node checks passed for the WebGL bridge's missing-channel, constructor/post error, recovery, reuse, and send cases. Muted headless Chromium checks with synthetic messages covered the four display states, safe name rendering, stale-table retention and recovery, row limit, highlight, drink clamp, layout at 1920 × 1080 and 800 × 800, fullscreen, and absence of page resource requests. These did not open the game.
- Unity, the game, `unity test`, and sound were not started. No Unity tests were run. The actual Windows monitor activation, rendering and cleanup, browser build integration, popup/touch-device behavior, and end-to-end live updates remain for the other agent to verify.
- Rider `jb` was not on PATH, so inspections and formatter checks were not run. No commit, push, or publication was performed.

## Second round

- Updated `AudienceScreen.DrawPage` and `audience.html` with a larger HUD-coloured live ping, a yellow next-target panel, larger eight-row rankings, and a larger idle prompt. The page loads local Barlow Condensed ExtraBold and SemiBold with their OFL licence; names remain plain text and the stale table is retained.
- Changed the browser button to use `matchMedia("(any-pointer: fine)")`. Removed the unused `AudienceState.Build` denominator and addressed the listed inspection suggestions in the screen and tests.
- MSBuild compiled the game and both test assemblies using Unity's bundled references and a temporary targets file, which was removed. Muted headless Chromium synthetic checks covered states, stale data, text safety, row limits, ping size and colour, long names and pointer detection; the final yellow-panel styling adjustment was not rechecked in Chromium. `git diff --check` passed.
- `python Tools/inspect.py` could not run because `jb` was not available; the formatter was not run. Unity, tests, game, sound, real builds, actual pointer devices and Windows display rendering were not run or checked. No commit or push was made.