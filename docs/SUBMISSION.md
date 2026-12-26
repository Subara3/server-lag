# Submission text (Devpost)

Text to paste into the Devpost form. The form's own field names may differ; each block below says what it is for.

## Project name

SERVER LAG

## Tagline (one line)

A two-minute booth game: deliver drinks in an esports arena while every delivery makes your own ping worse.

## Category

Category 3: Event Mini Game

## Links

- Play in the browser: https://subara3.com/freegame/server-lag/
- Source: https://github.com/Subara3/server-lag
- Windows build: https://github.com/Subara3/server-lag/releases/tag/v1.0.0
- Video: (YouTube address)

## About the project

### Inspiration

Everyone who plays online games knows the feeling: you press the key, and the character moves a moment later, straight into a wall. It is infuriating in a match and very funny to watch. SERVER LAG turns that feeling into the whole game, and puts it where esports fans already are: on the arena floor.

The title works twice. You are the server who carries the drinks, and you are lagging against the server.

### What it does

You are the drink runner at an esports event. A yellow beam marks the seat of the player who ordered. Deliver the drink and the next seat lights up.

Every delivery moves your ping one step: 20, 60, 100, 150, 200, 300, 400, 500, 640, 800, 999 ms. The camera still answers at once. Only your body obeys late, by exactly the ping on screen. Run into a wall, a person or a crate and you fall over and spill. An empty glass or the two-minute clock ends the run, and your result reads "I survived up to PING 640".

The ping is the difficulty, and each step adds something that online players will recognise:

- From ping 150, people start walking across your path.
- From ping 300, the other people lag too: they teleport a few metres.
- From ping 400, packet loss: for 0.6 seconds your keys are not sent.

Every hazard is announced before it happens (a shrinking circle on the floor, a countdown bar), so a player who has seen it once can learn to deal with it.

It is built for a booth:

- No explanation needed: three lines on the title screen, and the first delivery is at ping 20.
- A run is two minutes at most. If nobody touches the machine, a demo run plays by itself.
- An announcer and a crowd react to what you do, with captions on screen.
- Today's ranking, with an optional six-letter name for the top five.
- A result card to take away: a photo of your best fall, your ping, and a nickname for your connection ("Coffee Shop Wi-Fi", "Carrier Pigeon").
- A QR code that opens the browser version as a challenge: "A friend challenges you: beat PING 640". The link carries only the ping and the time.
- Ten sponsor boards with ads for made-up brands. Booth staff can replace them with real sponsor names or images by editing a text file, without rebuilding the game.
- For staff: Esc pauses or quits a run, F2 shows the day's statistics, and a settings file controls run length, volume and the attract mode.

### How it was built

- Unity 6 (6000.1.3f1) with the Universal Render Pipeline and the Input System. One scene; the arena, the people, the interface and the ads are all built by code at run time.
- JetBrains Rider 2026.3 was the IDE. The code was written by an AI coding agent in an Air agent session inside Rider. One developer set the direction, played every build and made the decisions; the agent wrote the code, ran the tests and the builds, and reported what it had and had not checked.
- The lag is a small, tested piece of code: every input is recorded with its time, and the character is given the input from one ping ago. Packet loss and the "where your input is" ghost use the same record.
- 63 automated tests (33 Edit Mode, 30 Play Mode) run the real game: delayed movement, crashes, deliveries, teleports, packet loss, the result screen, the pause menu and the booth features. A bot that steers through the same delayed input plays the attract mode, and was used to tune how far players of different skill get.
- Tests and builds were run from the command line through the Unity CLI, on a copy of the project, with sound off.
- Everything that was not made in the project is CC0 or SIL OFL: character models by Quaternius, sound effects by Kenney, music from OpenGameArt, crowd sounds from Freesound. The announcer's voice is synthetic speech generated with an open model. Sources and licences are listed in CREDITS.md.

The day-by-day record of what was done with which tool is in DEVLOG.md (Japanese) and DEVLOG_en.md (English translation). AI_SHOWCASE.md describes how the agent was used, and what was not used.

### Challenges

- Making lag fun and not just annoying. The rule that fixed it: the camera never lags, only the body does, and the INPUT DELAY bar shows the key presses that are still on the way. You always know why you crashed.
- Keeping it fair at ping 999. Hazards are announced, the drink refills a little on each delivery, and the numbers were tuned with the bot.
- Sound made by an agent that cannot hear. Levels, loops and timing were checked by measuring the files and by tests, and then by the developer's ears.
- Licences. A commercial sound bundle was removed early so that every file in the repository can be redistributed.
- Browser builds: some bugs only appeared in a build, so every build was opened and checked, not only the editor.

### What we are proud of

- A stranger can walk up, play without a word of explanation, laugh at their own fall, and leave with a card that makes a friend want to beat it.
- The whole booth loop is there: attract mode, short runs, ranking, a shareable card, a QR challenge, sponsor boards, staff settings and statistics.
- The game explains a real thing about online play. After two minutes, anyone understands what 300 ms feels like.

### What we learned

- One clear rule (camera now, body later) is worth more than many features.
- A hazard is fun when it is announced and unfair when it is not.
- Automated play tests and a bot make it possible to change a game quickly without breaking it.

### What's next

- Real sponsor boards and event branding for a specific event, using the settings file.
- A world ranking across booths (the browser version already has a simple one).
- More "bad connection" events at high ping, each with its own warning.

## Built with

Unity, C#, Universal Render Pipeline, JetBrains Rider, JetBrains Air, Unity CLI, WebGL

## How JetBrains tools were used (short version)

The project was developed in JetBrains Rider 2026.3. All code was written by an AI coding agent in an Air agent session inside Rider, next to the open Unity project: the agent wrote the game, the tests and the build scripts, ran them, read the results and fixed what it found, while the developer directed the work and played the builds. Junie was not used. Rider's refactorings and inspections were not used by the agent. The full account, including what was not done, is in AI_SHOWCASE.md and DEVLOG_en.md, and the `.idea` folder is in the repository.
