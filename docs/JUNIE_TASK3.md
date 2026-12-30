# Task 3 for Junie: the audience screen

The category asks for a local live leaderboard "that can be displayed on a separate monitor at the event booth", stored and updated without Wi-Fi. The game has a local leaderboard (`Leaderboard.cs`), but it is only drawn on the player's own screen. Build a second screen for the people who wait in line. The project's rules are in `.junie/guidelines.md`; where this file and the guidelines differ, this file wins.

The working tree has uncommitted changes by the other agent (the input ghost, the close-up camera, the drink numbers). Leave them as they are.

## What the audience sees

One full-screen page, 16:9, readable from several metres away: few words, very large type, the game's colours and slanted slabs (`Look.cs`, `Hud.cs`, `Ui.cs`).

- **Always, on one side:** TODAY'S BEST, up to eight runs of today: place, name (or `#17`), ping, seconds. The order is `Leaderboard.Compare`. The newest finished run is highlighted until the next run starts.
- **While someone plays:** the current ping very large, the drink left as a bar, the seconds left, deliveries made, and **who is next to beat**: the lowest-placed run of today that the current run (ping cleared so far, time of the last delivery, crashes) has not beaten yet, e.g. `NEXT TO BEAT: ANA - PING 400`. If every run of today is beaten: `NEW BEST TODAY`. If there is no run yet today: `FIRST RUN OF THE DAY`.
- **After a run:** the result: ping reached, the rank name (`Hud.RankName`), and `#3 OF 27 TODAY`.
- **When nobody plays (title, or the self-playing demo):** the title, one line that says what the game is, and "YOUR TURN" for the next person. A demo run must never look like a visitor's run: show no live numbers and no NEXT TO BEAT for it.
- Runs today, small.
- A pause shows `PAUSED`.

## How it is built

1. **One source of truth.** A new `AudienceState.cs`: a plain serializable class with exactly what the screen shows, and a pure static function that builds it from plain values and a `Leaderboard`, so that Edit Mode tests can check it without a scene. Both versions below draw this state and decide nothing themselves. The comparison with the current run must reuse `Leaderboard.Compare`.
2. **Browser version.** A new static page `Assets/WebGLTemplates/Booth/audience.html`, opened in a second window from the same address, so that it can be dragged to the other monitor. The game sends the state as JSON over a `BroadcastChannel` through a new `.jslib` in `Assets/Plugins/WebGL/` (see `PingGameDownload.jslib`). Send when the state changed, at most five times a second, and once a second as a heartbeat, so that a page opened late fills itself. The page uses no library, no font or file from another site, and no network request. It writes text with `textContent` only, never `innerHTML`: names are typed by visitors. If no message has come for five seconds it says `WAITING FOR THE GAME` and keeps the last table. If `BroadcastChannel` is missing, the game must run on without an error. A small `AUDIENCE SCREEN` button in `index.html`, next to `FULLSCREEN` in the same style, opens the page with `window.open` and a fixed window name, so that a second press does not open a second window. Hide the button on touch devices. The page has its own full-screen control that disappears while full screen.
3. **Windows version.** A new `AudienceScreen.cs` draws the same state on the second monitor (`Display.displays[1]`). Draw it with an offscreen `Ui` layer (`Ui.CreateOffscreen`, 1920 x 1080) a few times a second and show that texture on a camera whose `targetDisplay` is 1, keeping 16:9. Note that `Ui.Begin` sets the global shader value `_PingUiScale`: the player's screen must not be drawn with the audience screen's scale. The player's camera, sound, frame order and cursor stay untouched. It opens with F3 on the title screen or, if `booth.json` has the new field `"audienceScreen": true`, by itself at the start. Off by default: a person at home with two monitors must not find a second window. Without a second monitor F3 does nothing except show a short note on the title screen. Unity cannot close a display again, so F3 does not close it; say that in a comment.
4. Release everything you create (textures, cameras) in `OnDestroy`. Allocate nothing big every frame: rebuild the state at most five times a second.

## Tests

Follow the style of the existing tests (Japanese names, Japanese comments that say why, short and deterministic).

- Edit Mode, in a new `Assets/Tests/EditMode/AudienceTests.cs`: next to beat in the middle, at the top, with no runs, with only runs of another day, and with equal ping but a faster time; a demo gives no live numbers; the newest run is marked; the JSON survives a round trip, with a name that contains `<` and `"`.
- Play Mode, in `GrayBoxPlayTests.cs`: the state follows a real run from title to playing to result; the demo stays "nobody plays"; drawing the audience screen into its texture does not change the scale used by the player's screen.

Every new Unity file needs a `.meta` file with a new random GUID; copy the form of a neighbour of the same type.

## Rules

- Files you may change: new `Assets/Scripts/AudienceState.cs`, `Assets/Scripts/AudienceScreen.cs`, `Assets/Plugins/WebGL/PingGameAudience.jslib`, `Assets/WebGLTemplates/Booth/audience.html`, `Assets/Tests/EditMode/AudienceTests.cs` with their `.meta` files; existing `Game.cs`, `GameShow.cs`, `Hud.cs`, `Ui.cs`, `BoothConfig.cs`, `Assets/StreamingAssets/booth.json`, `Assets/WebGLTemplates/Booth/index.html`, `GrayBoxPlayTests.cs`, `docs/BOOTH.md`, and your report `docs/JUNIE_CHANGES3.md`. If one more file is needed, change it and say why. Do not touch `README.md`, `AI_SHOWCASE.md`, `docs/SUBMISSION.md` or the development logs.
- Do not change how the game plays, the leaderboard's order, or the format of `ranking.json`.
- Do not start Unity, the game, or `unity test`. Do not play any sound. The other agent compiles your change, runs all tests on a copy through the Unity CLI, runs the inspections, looks at both screens, and sends you what fails.
- Do not run `git commit`, `git push`, or anything that publishes.
- When you are done, write `docs/JUNIE_CHANGES3.md` in English: what you built (file and method), the decisions you made that this file left open, each test and what it fixes in place, and what you could not check.
