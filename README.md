# SERVER LAG

![The title screen of Server Lag](docs/media/title.jpg)

A two-minute booth game for esports events. You are the drink runner in an arena. Every drink you deliver makes **your own ping worse**, from 20 ms up to 999 ms. The camera still answers at once; your body obeys late.

Built for the Cloud9 x JetBrains "Sky's The Limit" Hackathon, Category 3 (Event Mini Game).

- **Play in the browser:** https://subara3.com/freegame/server-lag/ (keyboard and mouse, a gamepad, or touch on a phone held sideways)
- **Windows build:** see [Releases](https://github.com/Subara3/server-lag/releases)
- **Video (1:56):** https://youtu.be/jaRQIFxz8Sk

> "Server" means both the person who serves drinks and the machine you are lagging against.

![A fall at ping 500: the drink spills](docs/media/spill.gif)

![Ping 999: the see-through copy stands where the input already is, the body runs behind](docs/media/ghost.jpg)

## How it plays

- Carry the drink to the seat marked with the yellow beam. Deliver it and the next seat lights up.
- Each delivery moves the ping one step: 20, 60, 100, 150, 200, 300, 400, 500, 640, 800, 999.
- What you press is recorded with its time and reaches your character one ping later. The INPUT DELAY bar shows the key presses that are still on the way, and from about ping 200 a see-through copy of you runs ahead to where your input already is.
- Run into a wall, a person or a crate and you fall over and spill. A person or a crate costs 35 % of the drink and a wall 12 %, and nothing refills it: three such collisions end the run. For a moment after a delivery or after getting up, a collision costs nothing. An empty glass ends the run. So does the clock (120 seconds).
- Your result reads "I survived up to PING 640".
- Just for fun, and worth nothing: a beach ball you can kick, a cat that crosses the floor (it runs if you get close, and comes over to watch when you fall), and a support desk that reassures you while you are on the floor ("YOUR CONTROLLER IS PROBABLY FINE."). None of them has a collider, so they never change a run.

| Controls | Keyboard and mouse | Gamepad | Touch |
|---|---|---|---|
| Move | WASD or arrow keys | Left stick | Drag on the left half |
| Look | Mouse | Right stick | Drag on the right half |
| Start, retry | Space, Enter or click | A or Start | Tap |
| Jump (it does nothing useful, and it lags like everything else) | Space | A | |
| Input ghost on / off | G | | |
| Sound on / off | M | | In the menu |
| Menu: pause, quit the run, volume, look speed | Esc | Back / View | The MENU button |
| Name for the ranking (top 5 only, optional) | Type or click the on-screen keys; Enter confirms, Esc skips | D-pad and A | Tap the on-screen keys |

Touch is there because the QR code on the result card is scanned with a phone. It was checked in a desktop browser with generated touch events, not yet on a real phone.

## The ping is the difficulty

| From ping | What is added | How you are warned |
|---|---|---|
| 20 | Input delay only. One more person or crate in the arena per delivery. | The INPUT DELAY bar. |
| 150 | Some of the new people walk back and forth. | |
| 300 | Other people lag too: they teleport a few metres. | The person stops and blinks, and a purple circle shrinks on the floor where they will appear. |
| 400 | Packet loss: for 0.6 seconds your keys are not sent, and your character keeps doing what it did last. | A "PACKET LOSS INCOMING" bar counts down for 1.1 seconds first. |

Every hazard is announced before it happens, so a player who has seen it once can learn to deal with it.

## Made for a booth

- **No explanation needed.** Three lines on the title screen, and the first delivery is at ping 20.
- **A screen for the queue.** A second monitor shows the live ping, the drink that is left, today's ranking and the score to beat next. It runs on the same machine, with no Wi-Fi: a button on the title page in the browser, F3 on Windows.
- **Attract mode.** If nobody touches the machine, a demo run plays by itself. Any button starts a real run at once.
- **Short runs.** Two minutes at most. Only a run that reaches today's top five is asked for a name (up to six letters, typed or clicked on an on-screen keyboard). The name starts as "YOU", so one press of OK is enough; it can also be skipped, and it skips itself after 20 seconds. Everyone else is a numbered run.
- **A caster and a crowd.** An announcer calls the run ("Great delivery!", "That's gotta hurt!", "Six forty! That's dial-up territory!") with captions on screen, fills quiet moments with small talk ("What do you think is in that drink, anyway?", "Is it just me, or is the connection kind of laggy?"), and the crowd groans, gasps, claps and whistles at what happens.
- **Today's ranking.** Higher ping wins; with the same ping, the faster delivery wins, so two perfect runs are still ordered.
- **A card to take away.** A photo of your best fall, your ping, a nickname for your connection ("Coffee Shop Wi-Fi", "Carrier Pigeon") and today's rank, as a 1200x630 image.
- **A QR code that is a challenge.** It opens the browser version with your run as the target: "A friend challenges you: beat PING 640". The link carries only the ping and the time, so no server is needed.
- **Sponsor boards.** Ten boards in the arena show ads for made-up brands ("Packet Loss Pizza: 1 in 5 slices never arrives"). A text file swaps them for real sponsor names or image files, without rebuilding the game.
- **Resets itself.** An untouched result screen returns to the title after 45 seconds.
- **Booth stats.** F2 shows runs today, average run length and how far people got.
- **A way out.** Esc stops the clock and offers to quit the run, for the visitor who started by accident. Left alone for 40 seconds, the menu returns to the title by itself. Volume and look speed are set in the same menu.
- **Quiet when it has to be.** M mutes the game, and the settings file can lower the volume, keep the demo silent or turn the announcer off.

Setup notes for staff are in [docs/BOOTH.md](docs/BOOTH.md).

## How it is made

Unity 6000.1 (URP 17.1, Input System). The IDE is JetBrains Rider.

- **Almost no art files.** The arena with its two tiers of stands, the crowd of about 2900, the tray and the drink, the interface and the ads on the boards are built at run time from Unity's built-in shapes and eight small shaders in `Assets/Resources/Shaders/`. The binary assets are nine CC0 character models with one shared animation file, 26 CC0 sound effects, 18 sound effects computed by `Tools/make_sfx.py`, two CC0 music tracks with CC0 crowd recordings, 66 synthesized announcer lines, and one open-licence font.
- **Lag as data.** `InputDelayLine` stores each change of input with its time and plays it back one ping later. The same record draws the INPUT DELAY bar, the input ghost (a see-through copy of you, standing where your body will be once every key has arrived) and the two trails on the result screen.
- **Music with a fallback.** The game plays two CC0 tracks and CC0 crowd recordings from `Assets/Resources/Music/`; the track speeds up a little as the ping rises and drops in pitch during slow motion. If those files are removed, `Music.cs` computes its own four loops (drums, bass, arpeggio, lead), a crowd murmur and a cheer instead.
- **A voice chosen by a transcript.** The announcer lines were generated with Kyutai's Pocket TTS by `Tools/make_voice.py`. It makes several takes of each line, transcribes them with a speech recogniser, and keeps a take that is heard as the written line, so no line goes in unchecked even though nobody listened to all of the roughly 450 takes.
- **Own QR encoder.** `QrCode.cs` (byte mode, error correction level M, versions 1 to 6) has no dependencies. Its output was compared module by module with a reference library.
- **Interface layer.** `Ui.cs` is a small immediate-mode layer for slanted slabs, halftone and stripe patterns and skewed text, drawn by an overlay camera. The result card is drawn with the same code into an image.
- **A bot.** `Bot.cs` steers with the same delayed input a player has. It runs the attract mode and is used to measure how far a player with a given skill gets.
- **Tests.** Edit Mode tests cover the delay line, the share link, the QR code, the booth settings and the day's statistics. Play Mode tests run the real game: delayed movement, crashes, deliveries, teleports, packet loss, the result screen, the idle return, the demo, the Esc menu, and the extras (that the cat and the ball never change a run).

## Run it

- **In the editor:** open the project in Unity 6000.1.3f1, then choose `PingGame > Play GrayBox`.
- **Windows build:** `PingGame > Build Windows Version` writes `Builds/Windows/PingGame.exe`.
- **Browser build:** `PingGame > Build Browser Version (WebGL)` writes `Builds/WebGL/`. Put that folder on any static web host.
- **Tests:** `Window > General > Test Runner`, or the Unity CLI: `unity test . --mode EditMode` and `unity test . --mode PlayMode`.
- **Code inspection and formatting:** `.editorconfig` holds the code style and `ping-game.sln.DotSettings` holds the naming rules, so Rider checks and formats in the style the project uses. `python Tools/inspect.py` runs the JetBrains inspection (`jb inspectcode`) and fails when a finding appears that is not in the recorded list (20 findings, each explained in AI_SHOWCASE.md). `jb cleanupcode ping-game.sln --profile="Built-in: Reformat Code" --no-build` formats the code; on the committed code it changes nothing. Both need `dotnet tool install -g JetBrains.ReSharper.GlobalTools`, and the solution file that Unity or Rider writes when the project is opened. Unity names that file after the folder, and the commands and the naming rules expect `ping-game.sln`, so clone into a folder named `ping-game`.

## Repository map

| Path | What is there |
|---|---|
| `Assets/Scripts/` | The game. `Game.cs` runs a round, `Arena.cs` and `StageSet.cs` build the hall, `Character.cs` builds the people, `Hud.cs` and `Ui.cs` draw the interface. |
| `Assets/Resources/` | Shaders, sound effects, fonts, one material. |
| `Assets/StreamingAssets/booth.json` | Settings for booth staff. |
| `Assets/Tests/` | Edit Mode and Play Mode tests. |
| `Assets/Editor/` | Scene builder and build menu. |
| `Tools/` | Scripts that made the assets: character conversion, sound effects, the announcer's voice, build packaging, and the video (`Tools/video/`). |
| `Assets/WebGLTemplates/Booth/` | The full-window page for the browser version. |
| `docs/` | Booth guide, video script, submission text, screenshots (`docs/media/`), and a guide in Japanese on where each build goes. |
| `DEVLOG.md`, `DEVLOG_en.md` | What was done with which tool, in order. The log was kept in Japanese; `DEVLOG_en.md` is its English translation. |
| `AI_SHOWCASE.md` | How JetBrains tools and an AI agent were used. |
| `docs/AI_WORKFLOW_DETAILS.md` | The full record behind it: every refactoring, finding and decision. |
| `.editorconfig`, `ping-game.sln.DotSettings`, `.junie/guidelines.md` | The code style and the naming rules that Rider follows, and the project's rules for Junie. |
| `CREDITS.md`, `ThirdParty/` | Sources and licences of everything not made here. |

## Credits

Character models and animations by Quaternius (CC0). Sound effects by Kenney (CC0). Music by vitalezzz (CC0, from OpenGameArt). Crowd and water sounds by timothyd4y, FoolBoyMedia, deleted_user_2104797, phmiller42, noah0189, CHallSmith, AlaskaRobotics, kyles, SoundCollectah, qubodup and swordofkings128 (CC0, from Freesound). Announcer lines generated with Pocket TTS by Kyutai (model licensed CC BY 4.0; built-in voice "marius", from Kyutai's CC0 voice donations). The brands on the ad boards are made up for this game. Font: Barlow Condensed by Jeremy Tribby (SIL Open Font License 1.1). Details in [CREDITS.md](CREDITS.md).

## Licence

The code, shaders and documents in this repository are released under the [MIT License](LICENSE). The third-party files listed in [CREDITS.md](CREDITS.md) keep their own licences (CC0 and SIL OFL 1.1), all of which allow redistribution in a public repository. The announcer lines were generated with a model licensed CC BY 4.0, which is credited above. Unity project settings and packages stay under Unity's terms.

SERVER LAG was made with Unity®. Unity is a trademark or registered trademark of Unity Technologies. Copyright © 2005-2026 Unity Technologies. All rights reserved.

 This project is not affiliated with or endorsed by Riot Games, and uses none of its names, art or assets.
