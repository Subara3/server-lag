# DEVLOG (English translation)

This is a translation of `DEVLOG.md`, the log kept in Japanese during development. It records which tools were used and what was done, as facts only. If the two differ, the Japanese file is the original.

A record of the tools used and the work done. Only facts are written here.

## 2026-12-25 3D version made only of gray boxes

### Tools used
- An AI coding agent was run in an Air agent session in JetBrains Rider 2026.3 (build 263.9005.99). It wrote the code, ran Unity, and ran the tests.
- Unity 6000.1.3f1 was launched in batch mode (`Unity.exe -batchmode`) and used to compile, generate the scene, and run the tests.
- Rider's refactoring and inspection features were not used this time.

### What was made
- `Assets/Scripts/`: the game itself.
  - `InputDelayLine.cs`: records input with timestamps and returns input that is older by the ping amount (the mechanism was moved over from the 2D prototype).
  - `Game.cs`: game flow (title, playing, result), ping stages, delivery detection, amount of drink left.
  - `PlayerRunner.cs`: runs using the delayed input. On a fast collision the character falls over under physics, then gets up.
  - `OrbitCamera.cs`: third-person view. It responds to the mouse and the right stick without delay.
  - `Arena.cs` / `GrayBox.cs` / `Bumpable.cs` / `Walker.cs`: build the floor, walls, 6 seats and obstacles at runtime from Unity's standard shapes (box, capsule, cylinder).
  - `Hud.cs`: ping, time left, amount of drink left, a bar showing the input delay, the direction of the delivery target, and the title and result text (IMGUI, in English).
  - `GameTuning.cs`: the tuning values in one place.
- `Assets/Editor/GrayBoxSceneBuilder.cs`: a menu item that rebuilds `Assets/Scenes/GrayBox.unity` (PingGame > Rebuild GrayBox Scene).
- `Assets/Tests/`: 8 EditMode tests (delay calculation) and 4 PlayMode tests (movement is delayed, hitting a wall causes a fall and a spill, a delivery raises the ping, the game ends when the drink is empty).

### What was checked
- Compilation passed in batch mode, and `GrayBox.unity` was generated.
- 8 of 8 EditMode tests and 4 of 4 PlayMode tests passed.
- During a test, the camera image was saved to image files. It was checked by eye that the venue, the seats, the obstacles, the delivery marker, and the cup flying off after a fall were rendered (the test used for this check was deleted after the check).
- On-screen text and bars (IMGUI) do not appear in images made this way, so their display is not checked.
- A check by a person actually playing has not been done yet.

### Assets
- No external assets were used. All shapes are Unity's standard primitives, and colors are set in code.

## 2026-12-25 Game feel, funny moments, result screen

### Tools used
- Same as the previous entry (the AI agent in Rider's Air agent session, Unity 6000.1.3f1 in batch mode).
- The Unity editor was left open, so a copy of the project was made in a temporary folder, and the tests and image output were run there.
- ffmpeg: cutting out sound effects, converting them, matching their volume, and making waveform images.

### What was made
- Slow motion and screen shake at the moment of a collision (`Game.cs`, `OrbitCamera.cs`).
- A person who is hit falls over, and a person hit by the falling body also falls over. They get up after a while (`Knockable.cs`, `Walker.cs`, `Arena.cs`).
- Sound effects (`Sfx.cs`). It uses the files in `Assets/Resources/Sfx/`, and makes any missing sound by computing a waveform.
- The result screen: the view moves to directly overhead, and a replay is drawn on the floor with the trail of where the player would have been if movement had followed the input (blue), the trail of where the player actually was (white), and the places of collisions (red ×) (`ReplayView.cs`). It shows the number of deliveries, the number of collisions, the number of people knocked over, and a nickname that compares the result to a kind of connection (`Hud.cs`).
- 2 PlayMode tests were added (a person falls over and gets up, the result and the trail replay appear).

### Assets
- 7 sounds were cut out of the Sonniss #GameAudioGDC Bundle (2019 edition, Part 5) and used. The list, the processing done, and the license are in `CREDITS.md`.
- The sounds were chosen by file name and by waveform image. They were not checked by actually listening.

### What was checked
- In the copy of the project, 8 of 8 EditMode tests and 6 of 6 PlayMode tests passed.
- Using image output, it was checked by eye that people falling over, and the trails and × marks on the result screen, were rendered (the test used for this check was placed only in the copy).
- How the on-screen text (IMGUI) looks, and how the sounds sound, are not checked.
- Automatic fetching of the hackathon rules page (cloud9.devpost.com/rules) was refused with a 403, and the clauses on third-party assets could not be checked.

## 2026-12-25 People warping (with a warning)

### Tools used
- Same as the previous entry (the AI agent in Rider's Air agent session, Unity 6000.1.3f1 in batch mode run on the copy of the project, ffmpeg).

### What was made
- From ping 300 on, people jump to another place (`Warper.cs`, `Arena.cs`). Before jumping, the person stops on the spot and blinks, and a purple circle and line appear on the floor at the destination. The person jumps at the moment the circle has shrunk to the size of a person.
- The length of the warning is "0.9 seconds + the ping at that time". The destination is chosen from places at least 2 m from the player, avoiding the area in front of the seats and other obstacles.
- If the player is at the place where a person arrives, the player is knocked over (`PlayerRunner.Knock`). A person who is knocked over during the warning does not jump.
- At the stage where warping begins, an explanation is shown on screen for 5 seconds (`Game.Hint`, `Hud.cs`).
- Sounds: the warning sound (made in code), and the sound on arrival (1 more added from the Sonniss bundle; recorded in `CREDITS.md`).
- 3 PlayMode tests were added (the person does not move during the warning and moves to the destination when it ends, the player is knocked over if at the destination, nobody jumps while the ping is low).

### What was checked
- In the copy of the project, 8 of 8 EditMode tests and 9 of 9 PlayMode tests passed.
- Using image output, it was checked by eye that the purple circle and line appear, and that after the warning a person appears at the place of the circle.
- After that, the visible part of the blink was changed from 50% to 65%. The tests were not rerun after this change.
- Whether the player can actually dodge after seeing the warning (a check by playing) is not checked.

## 2026-12-25 Checking the hackathon rules

- cloud9.devpost.com/rules was opened with a browser extension for Chrome and read in full (because automatic fetching returned a 403).
- The clause on third-party assets said that they can be used if you hold the rights and licenses needed to use and submit them.
- The repository is required to be public, to include an open source license file, and to contain all the source and assets needed to run.
- The Sonniss sound effects are not under an open source license, so how to reconcile them with this condition is undecided (waiting for the developer's decision).

## 2026-12-25 Replaced the sound effects with CC0 ones

- Because the rules require the repository to be open source, the 8 Sonniss sound effect files and the copy of the license were removed from the repository.
- In their place, 23 files were added from Kenney's (kenney.nl) CC0 sound effect packs "Impact Sounds", "Interface Sounds" and "Digital Audio". The list is in `CREDITS.md`, and copies of each pack's License.txt are in `ThirdParty/`.
- They were fetched with curl and Python, and for each pack it was checked that the bundled License.txt is CC0.
- `Sfx.cs` was rewritten so that when several sounds of the same kind are present, one is chosen at random (3 collision sounds, 5 footstep sounds, and so on).
- No CC0 sound suitable for the venue's crowd murmur was found, so there is none for now. The sound of the cup flying and the result screen sound are made in code.
- In the copy of the project, 8 of 8 EditMode tests and 9 of 9 PlayMode tests passed, and it was checked that all 23 files can be loaded. How the sounds sound is not checked.

## 2026-12-25 Look of the venue and characters, features for the booth

Tools used: Rider (the AI agent in an Air agent session), Unity 6000.1.3f1 in batch mode, Chrome (checking the event pages).

- The event's resources page (cloud9.devpost.com/resources) was read. It was confirmed that it says Category 3 entries should use their own art, names, sounds and so on, and that no official characters or official assets are provided for use. The characters were made original.
- The look was made without adding any image or 3D model files, using only Unity's standard shapes (sphere, capsule, box, cylinder) and 4 self-made shaders (`Assets/Resources/Shaders/`: glowing surfaces, light beams, text inside the venue, the big screen). Text uses Unity's built-in font (LegacyRuntime.ttf).
- The venue (`StageSet.cs` `Arena.cs` `Look.cs`): dark audience seating with about 600 spectators (with light sticks; low-polygon spheres merged into 1 mesh per row), a big screen on the north side, 8 ceiling lights with light beams, a glowing grid on the floor, fog, and screen effects such as bloom.
- The big screen (`BigScreen.cs`): a broadcast camera circles the player, and the screen shows that image and the current ping.
- Sponsor slots: 8 boards on the outer wall and 2 beside the screen. They switch between "SPONSORS WANTED", "YOUR LOGO HERE" and "THIS SPOT IS OPEN" every few seconds. No real names were used.
- Characters (`Character.cs`): two-heads-tall proportions. The player is a staff member with a cap and an apron, the competitors at the seats wear headsets, and the spectators' hairstyles, accessories and clothing colors vary by random numbers. Walking, blinking, eyes turning into × when knocked over, and a competitor raising their hands and hopping when served are animated by calculation.
- On a delivery, confetti appears, the audience hops, and the delivered drinks line up on the desk. As the ping rises, the venue's base color shifts from blue toward red (it does not pass through purple, because purple is used for the warp warning).
- The result card (`ResultCard.cs`): the broadcast camera takes a photo shortly after a fall, and a 1200×630 image is made with the delivered ping, the nickname, the stats and that day's rank laid over it. It is shown on the result screen and saved as a PNG in `Application.persistentDataPath/cards/`.
- The leaderboard (`Leaderboard.cs`): saved in a file on this machine. A higher delivered ping ranks higher; for the same ping, an earlier time of the last delivery ranks higher. Ranks are given within the same day. It does not ask for a name and uses a serial number instead.
- For the booth: on the title screen the camera slowly circles the venue. If there is no input for 45 seconds while the result is shown, it returns to the title.
- In the copy of the project, 12 of 12 EditMode tests and 10 of 10 PlayMode tests passed. The look was checked by exporting 13 images and the result card PNG. Based on those, the warp warning circle, which was blown out to white, was made purple; the floor gloss and colored lights, which were too strong, were weakened; and the big screen was moved lower.
- Not checked: how the on-screen text (IMGUI) looks, the sound, and the performance load when a person plays. `GrayBox.unity` has not been rebuilt yet (fog and ambient light are applied at runtime, so this does not affect playing. PingGame > Rebuild GrayBox Scene is needed before a build).

## 2026-12-25 QR code and challenge link, browser and Windows builds

Tools used: Rider (the AI agent in an Air agent session), Unity 6000.1.3f1 in batch mode, Python (comparing QR codes with qrcode and OpenCV), Chrome (opening and operating the exported browser build with a browser extension).

- `GrayBox.unity` was rebuilt (fog and ambient light are saved in the scene, so fog is not left out of builds either).
- QR code (`QrCode.cs`): written from scratch without external libraries (byte mode, error correction level M, versions 1 to 6). For 6 different lengths, it was checked that the output does not differ by even 1 module from the output of Python's qrcode library. The QR code as placed on the result card could be read with OpenCV. Reading with a smartphone is not checked.
- Challenge link (`ShareLink.cs`): the content of the QR code is "the browser build's address + the delivered ping + the seconds". When opened, the challenge is shown on the title screen, and the result screen shows whether it was beaten. No server is used.
- In the browser build, pressing the C key on the result screen downloads the result card PNG (`Assets/Plugins/WebGL/PingGameDownload.jslib`).
- Build menu (`Assets/Editor/BuildScript.cs`): the browser build, a browser build for debugging (with stack traces), and the Windows build.
- 2 bugs that occurred only in the browser build were fixed. Neither occurred in the editor or in the tests.
  - The floor turned pink: the standard material was not included in the build. `Assets/Resources/Materials/Lit.mat` was added and is now loaded.
  - It stopped partway through creating the seats: the stack trace from the debug build showed that the colliders of `GameObject.CreatePrimitive` had been stripped from the build. All shapes were replaced with built-in meshes plus the project's own colliders (`GrayBox.Make`, `Look.PrimitiveMesh`).
- During the replacement, a built-in mesh name was written wrongly and the characters became huge. All tests were passing, and it was noticed in an image. The name was fixed, and tests were added to check that the shapes have the same vertex count and size as `CreatePrimitive` (`ShapeTests.cs`, 6 tests).
- What was checked: the browser build was served on 127.0.0.1 and opened in Chrome. The venue was displayed, the content of the challenge link appeared on the title screen, and no exceptions occurred. For the Windows build, the only checks were that it built and that there were no exceptions in a 12-second batch launch (the screen was not looked at).

## 2026-12-25 Rebuilt on-screen display, music, packet loss, features for running the booth

Tools used: same as the previous entry. In addition, Python (numpy was used to examine the waveform of the generated music numerically).

- The on-screen display was rebuilt (`Ui.cs`, `Hud.cs`, shaders `UiShape` `UiText`). IMGUI was dropped. Slanted bands, halftone dots, stripes and slanted bold text are drawn by an overlay camera. This covers the title, play (PING, input delay, time left, amount of drink left, progress, the delivery target marker), the band shown when the stage goes up, the stamp shown on a spill, the result screen, and the leaderboard. It follows the developer's wish (a bold, slanted, high-contrast UI). The screens of any specific work were not copied.
- The font Barlow Condensed (SIL OFL 1.1) was added. Its source and license are in `CREDITS.md`.
- The result card (`ResultCard.cs`) was rebuilt with the same drawing method as the screen.
- Music (`Music.cs`): no audio files are used. At startup, 4 layers (drums, bass, arpeggio, melody), the venue murmur and cheers are made by calculation. As the ping rises, layers are added and the tempo gets slightly faster, and the pitch drops during slow motion.
  - It cannot be checked by ear, so a test wrote it out as WAV and it was examined numerically. Clipping was 0%, the first note of the melody was 665 Hz (the target was E5 at 659 Hz), and the kick was on the beat. 94% of the drum energy was concentrated below 150 Hz, so the hi-hat and hand claps were raised and the bass was moved up 1 octave. How it sounds after the adjustment is not checked.
- Packet loss (`Game.UpdateLoss`): from ping 400, input sometimes stops arriving for just 0.6 seconds (the input sent just before continues). From 1.1 seconds before, a warning and a bar of the time remaining are shown on screen.
- Autopilot (`Bot.cs`, `Game.Autopilot`): heads for the delivery target with the same delayed input as the player, and avoids people, boxes and warp destinations.
- If nobody touches the title screen for 18 seconds, an automatic demo run (attract mode) plays (40 seconds, or until the drink is empty). Pressing anything starts a real run on the spot. Demo runs are not recorded on the leaderboard.
- Booth configuration file (`BoothConfig.cs`, `Assets/StreamingAssets/booth.json`): the event name, sponsor names (shown on the ad boards; long names are shrunk to fit), the QR destination, the time limit, and the number of seconds of idling before returning. It can be changed without opening Unity. The guide is `docs/BOOTH.md`.
- A statistics screen for staff (F2): the number of runs that day, the average length of a run, an estimate of runs per hour, and the distribution of which stage was reached.
- The browser build's page was changed to a custom one that fills the whole screen (`Assets/WebGLTemplates/Booth/`).
- On the leaderboard, a record with no deliveries is now shown as "NO DELIVERY". The debug keys (which change the ping stage) were made to have no effect in distributed builds.
- Documents for the submission were written: `README.md`, `AI_SHOWCASE.md`, `docs/BOOTH.md`, `docs/VIDEO_SCRIPT.md` (all in English). The title is provisionally "Server Lag" (the developer will decide). There is no license file yet (the developer will decide).
- What was checked:
  - The new on-screen display was looked at by exporting each scene as an image. Problems such as dull colors (a missed conversion to linear color space) and halftone dots appearing over images were fixed.
  - The browser build with the new on-screen display and music was opened in Chrome. It went from start, through play, ending by a spill, to the result screen without exceptions.
- The difficulty was measured with the autopilot (a test for this check was placed only in the copy, and run at 4x speed).
  - Run 1 (24 runs): 3 levels of delay anticipation × 8 runs. Every run completed up to ping 999 and finished in 25 to 57 seconds. With the setting that does not anticipate the delay, there were 4 to 11 collisions per run.
  - Run 2: a delay of "0.25 seconds from seeing to re-steering" was added to the autopilot, and 3 drink balance settings were compared (4 runs per skill level. The last setting was stopped partway, so it has 5 runs).
    - Amount restored on delivery 30, amount lost on a person or box 25 (the values until then): all 12 runs completed. A run with 27 collisions also completed.
    - Amount restored 15, amount lost 25: 11 of 12 runs completed.
    - Amount restored 10, amount lost 30: with the setting that does not anticipate the delay, 3 of 4 runs ended at ping 640 and 1 completed. The 1 run with the setting that half anticipates completed.
  - Based on this, the amount restored was changed from 30 to 10, and the amount lost on hitting a person or box from 25 to 30 (`GameTuning.cs`). The amount lost on a wall stays at 12.
  - The autopilot is not a substitute for a person. No check by a person playing has been done.
- Why it was stopped partway: the test for this check and the browser build that had been left open kept producing sound and disturbed the developer. Both were stopped.
- Mute was added. The M key toggles it (remembered on the next launch), plus `volume` and `muteDemo` in `booth.json`, and `mute=1` in the browser build's address. Batch runs (automatic checks) always start silent.
- `GrayBox.unity` was rebuilt (to put the new values into the scene).
- In the copy of the project, 26 of 26 EditMode tests and 17 of 17 PlayMode tests passed (with mute and the new balance in place). After that, only the display position of "DEMO PLAY" was lowered.
- The browser build and the Windows build were exported again and placed in `Builds/WebGL` (about 19 MB) and `Builds/Windows` (about 95 MB).
  - The browser build was served on 127.0.0.1 and opened in Chrome with `mute=1`. It appeared in the custom full-screen page, the demo run started when it was left on the title, and a click started a real run that went to the result screen without exceptions.
  - For the Windows build, the only check was that there were no exceptions in a silent 12-second batch launch. The screen was not looked at.

## 2026-12-26 Characters changed to CC0 models, tray and cocktail rebuilt, title and license settled

Feedback from the developer after playing: the depiction of the people is not good, and neither is the way the tray and cup look stuck together. It should sway and spill, even if only visually; it should be a cocktail, not water; it should look luxurious. The developer also replied that the title "SERVER LAG" is OK and that a license may be added.

Used: the Air agent inside Rider 2026.3.2, Unity 6000.1.3f1 (batch runs), Blender 3.5 (background runs), Chrome (reading asset pages, checking the browser build).

- Character assets were searched for. Purchased assets cannot be put in a public repository, so they were excluded, and only CC0 ones were compared.
  - Kenney "Mini Characters" are blocky and two heads tall, and Quaternius "Universal Base Characters" have no clothes. Quaternius "Ultimate Modular Men / Women" are clothed people with fuller body proportions and come with animations such as walking, running and waving, so these were chosen.
  - The author's distribution folder (Google Drive) returned "quota exceeded" that day, and not a single file could be fetched. itch.io and OpenGameArt did not have the same pack.
  - They were fetched from Poly Pizza, where the same models are posted one by one. The license shown on each page was read, and only the 9 models shown as CC0 1.0 were used. The 3 models shown as CC-BY 3.0 (a suit, another version of a worker, a sci-fi style one) were not used.
- Conversion: `Tools/convert_characters.py` was run in Blender 3.5 in the background to turn GLB into FBX. The 4 meshes of each model are merged into 1, and only 10 of the 24 animations are put into `Anims.fbx`, which all characters share.
  - The first time, 0 animations came out. This was because Blender had named the imported animations in the form "armature name|animation name_armature name". The handling of the names was fixed.
- On the Unity side:
  - `Assets/Editor/CharacterImport.cs`: settings to import the FBX files in `Assets/Resources/Characters/` with Legacy animation.
  - `Assets/Scripts/Humanoid.cs`: places the model, changes the clothing and skin colors, plays animations, and overrides bone orientations after the animation (a 2-bone calculation that makes an arm reach a target, the legs, the palm).
  - `Assets/Scripts/Character.cs`: shows the staff member, the competitors and the spectators using the models. The staff member supports the tray from below with the right hand. The competitors sit and type, and raise both hands when served. A person who is knocked over flails their arms and legs, and stars circle above their head. If the model cannot be loaded, it switches to the earlier two-heads-tall character.
  - `Assets/Scripts/DrinkTray.cs` and `Assets/Resources/Shaders/Drink.shader`: the tray follows the hand on a spring, the glass slides and tilts on the tray, and the liquid surface tilts and ripples with acceleration (a mesh rebuilt every frame). The contents are a pink-to-light-blue gradient with rising bubbles. It has ice, a citrus slice, a straw and a glowing rim. Whatever goes over the rim flies off as droplets. On a fall, the tray, glass, ice and droplets fly off separately, and a puddle stays on the floor. The calculation of the remaining amount (`Game.Drink`) was not changed.
  - The drinks delivered to the desks were changed to the same glass.
- Things found in images and fixed (the tests were all passing):
  - The characters did not appear and only the tray was floating. Height was being measured with `SkinnedMeshRenderer.localBounds`, and the scale factor was almost 0. It was changed to measure by the size of the mesh itself.
  - The feet of the seated competitors stretched down to the floor. In this model, the foot bone is not a child of the shin bone. The relation between the shin and the foot in the standing pose is now remembered, and when the leg is bent the foot is placed at its end.
  - Seen from a distance, the glass was small and the remaining amount could not be read. The tray and glass were made bigger (glass height 0.30 → 0.42).
  - The staff member's face was blown out to white by the drink's light. The light was weakened (2.4 → 1.5). The images were not looked at again after this change.
- Changes to make it lighter: the setting that re-measures each character's rendering bounds every frame was dropped in favor of a fixed box, and everyone except the staff member was changed to deformation by 2 bones. The effect was not measured.
- Tests: `人物のモデルが読めて転ぶとお盆が手を離れ起き上がると戻る` ("the character model loads, the tray leaves the hand on a fall and returns on getting up") was added (PlayMode has 16 tests in the main project).
  - The first time, it stopped on a compile error on the test side (a property was being called as a method), and the Unity instance used for the check would not exit. Only that process, which the agent itself had started, was stopped, and the error was fixed.
  - In the copy of the project, 26 of 26 EditMode tests and 19 of 19 PlayMode tests (16 in the main project and 3 check-only tests placed only in the copy) passed. They were run silent.
- The title was settled as "SERVER LAG" (the developer's reply). The working title wording was removed from `README.md`, and line 1 of the agent's instruction file was corrected.
- `LICENSE` (MIT) was added. The copyright holder's name was set to the value of git's user.name (this was not confirmed with the developer, so it will be mentioned in the final report). A license section was added to `README.md`, stating that the assets are under separate licenses.
- The sources of the character models (the page for each model) and the processing done were written in `CREDITS.md`, and a record of the check was placed in `ThirdParty/Quaternius-Characters-NOTICE.txt`. The License.txt that the author distributes could not itself be obtained.
- Not checked: how it looks and how heavy it is when a person plays, and the sound.

- The browser build and the Windows build were exported again, replacing `Builds/WebGL` (about 22 MB) and `Builds/Windows` (about 103 MB).
  - The browser build was served on 127.0.0.1 and opened in Chrome with `mute=1`. The title, the start, the characters (staff member, spectators, competitors at the seats), and the tray and cocktail appeared; the tray flew off on hitting a wall; and it went on to the result screen when the drink was empty. There were no exceptions in the console.
  - Things found then and fixed:
    - The "SOUND OFF" text shown while muted overlapped the stats at the bottom left of the result screen. It was moved to the right edge (below the time display).
    - Deliveries made in the demo run were counted in "BEST PING" on the result screen (while waiting on the title, the demo delivered 1 drink, and the result of the real run after it showed 20). It is no longer updated during the demo, and a check was added to the tests.
  - After the fixes, 26 of 26 EditMode tests and 19 of 19 PlayMode tests passed in the copy of the project.
  - The final browser build after the "BEST PING" fix was not opened in Chrome (this 1 point is the only difference from the version before it). For the Windows build, the only check was that there were no exceptions in a silent batch launch. The screen was not looked at.

## 2026-12-26 Added a guide on where to put things

- `docs/SHARE_GUIDE_ja.md` was written with the Air agent inside Rider. It is a list of where to put the browser build, the Windows build, the source and the video.
- Something learned while writing it: touch controls have not been made, so the game cannot be played by reading the result card's QR code with a smartphone. What to do about this is undecided.

## 2026-12-26 How the tray is held, and the ping waveform display

Used: the Air agent inside Rider, Unity 6000.1.3f1 (batch runs on the copy of the project, silent).

- The developer pointed out: "That is not a pose for carrying a cup and a tray." The cause was that the arm was stretched fully forward.
  - Changed to a waiter's hold: the elbow is bent, and the tray rests on the upturned palm beside and slightly above the right shoulder. The position is set as a proportion of the arm length (`Character.cs`).
  - The wrist orientation can now be specified by "the direction of the fingertips" and "the direction of the palm" (`Humanoid.PoseHand`). The plane of the palm is derived from the positions of the middle, index and little finger bones.
  - The spring that makes the tray follow the hand was changed to be damped by the difference in speed from the hand (`DrinkTray.cs`). Before the change, the tray lagged about 0.4 m behind while running, and the arm was stretched fully backward (noticed by checking images). An upper limit of 0.16 m was also set on how far it can separate.
- The developer suggested: "Show the ping like an electrocardiogram." The signal bars of the ping display were replaced with a scrolling waveform (`Hud.cs`). The higher the ping, the faster and more irregular the pulse. During packet loss it goes flat and shows "NO SIGNAL". The waveform is disturbed while the player is fallen. No sound was added.
- A bug found in the image check was fixed: when a real run was started in the middle of a demo run, the "DELIVERED!" band appeared right after the start and "GO!" did not appear (`Hud.cs` was missing the switch between runs).
- Check: 29 EditMode tests and 19 PlayMode tests (3 of them check-only tests in the copy) passed. The standing pose, running, and the on-screen display were looked at in images.
- In the same period, another session is adding the world ranking (`OnlineBoard.cs`, and additions to `Game.cs` and `Hud.cs`). The test counts above include that part (3 EditMode tests).
- `Builds` was not exported again (these changes are not in it).

## 2026-12-26 Ad boards changed to fictional ads; BGM, murmur and cheers changed to CC0 audio

Used: the Air agent inside Rider, Unity 6000.1.3f1 (batch runs on the copy of the project, silent), ffmpeg, Python, web search (searching OpenGameArt and Freesound).

- The developer asked: "Make the ads look like real ones. Make it possible to swap in real ones later." and "I want BGM, sound effects and cheers. Rights-free." The developer said purchasing could also be considered, but purchased assets cannot be put in a public repository, so CC0 ones were searched for and used (nothing was purchased).
- The ad boards (`Ads.cs`, `StageSet.cs`):
  - Ads for 8 fictional brands and 1 "YOUR LOGO HERE" ad are drawn into images with the same drawing method as the on-screen display (`Ui`), and shown on the 8 ad boards on the outer wall (landscape) and the 2 beside the screen (portrait), switching every 6 seconds. No image files are used.
  - Swapping: `sponsors` in `booth.json` (names only → an ad board with the name is drawn), and `adImages` / `bannerImages` (images placed in `StreamingAssets/ads`). They can be changed without rebuilding.
  - For the brand names, the only check was that a web search did not turn up a company or trademark of the same name (this is not a formal trademark search).
- Sound (`Music.cs`, `Assets/Resources/Music/`):
  - 2 tracks (OpenGameArt, by vitalezzz, CC0), and murmur and cheers (Freesound, CC0) were added. The license shown on each page was checked one by one and recorded in `CREDITS.md` and `ThirdParty/Music-and-Crowd-NOTICE.txt`.
  - If the files are present they are played; if not, it switches to the earlier "music made by calculation". The track during play gets slightly faster as the ping rises and gets lower during slow motion. When everything is delivered, a long cheer plays.
  - The agent cannot hear sound, so the tracks were chosen by their description, length, estimated tempo (130 to 140 beats per minute) and volume over time. Whether they fit as music is for the developer to judge by listening.
- Check: 31 EditMode tests and 20 PlayMode tests (3 of them check-only tests in the copy) passed. The 18 ad images and images of the venue were looked at. Swapping in images was checked by placing actual PNG files in the copy of the project (the Windows / editor path only. The browser build's path is not checked).
- Not checked: how the sound sounds (the mood of the tracks, the volume balance, the seam in the murmur loop). `Builds` was not exported again.

## 2026-12-26 Crowd reactions, sound effects, announcer voice, collision effects, name entry

Used: the Air agent inside Rider, Unity 6000.1.3f1 (batch runs on the copy of the project, silent), ffmpeg, Python (numpy), the speech synthesis tool Pocket TTS and the speech recognition tool faster-whisper, both already installed on this machine, and web search (Freesound, Kyutai's distribution pages). No software or models were newly installed.

- Requests from the developer: "I want 'Aww', 'Ooh!!', applause and whistles." "The sound effects are uncool. Something like 'bi-bi-bi-bi!'" "I want things like 'Great'. An announcer would be fine too." "The way the water spills and the 'splash' impact on a collision are not strong enough." "Have people type a name when they make the ranking (mouse is fine too, and it can be skipped)."
- Crowd reactions (`Crowd.cs`, `Assets/Resources/Crowd/`): 17 clips were cut from 8 CC0 recordings on Freesound (`Tools/cut_crowd.py`). "Aww" on a collision, surprise when everything is spilled, a cheer or applause and whistles on a delivery, and "Ooh" when the ping rises a lot.
- Sound effects (`Sfx.cs`, `Tools/make_sfx.py`): 17 sounds were made by computing waveforms: the ping-up sound (a "bi-bi-bi-bi" sound that descends), packet loss, warp, a sparkle on delivery, a low thud for impact, the start sound, a fanfare for 1st place, the result sound, and the key sound for name entry. The 3 water sounds are CC0 from Freesound.
- The announcer (`Announcer.cs`, `Assets/Resources/Voice/`, `Tools/make_voice.py`):
  - 48 lines were written, and each line was read 6 to 8 ways by Pocket TTS (Kyutai; the model is CC BY 4.0) with its bundled voice "marius" (a donated CC0 voice). The voice cloning feature was not used.
  - The agent cannot hear sound, so everything was run through speech recognition, and from those that were recognized exactly as the line, ones that were loud and not drawn out were chosen.
  - At first they were chosen with a small recognition model (tiny). When 10 doubtful ones were listened to again with a large model (large-v3), 7 were heard differently from the line (for example, "New number one!" as "No, go on."). All of them were chosen again with large-v3, and the 3 that still remained were reworded and remade. In the end all 48 were recognized exactly as the line by large-v3.
  - Subtitles are also shown on screen. The announcer can be turned off with `commentary` in `booth.json`.
- On a collision (`Impact.cs`, `GameShow.cs`): a momentary freeze (0.07 to 0.11 seconds), a momentary camera push-in, a ring running across the floor, sparks, and blobs and droplets of the drink flying in an arc, landing on the floor and becoming colored marks. Before, spheres rolled on the floor.
- Name entry (`NameEntry.cs`): appears after the result only for runs that are in that day's top 5 and delivered at least 1 drink. Up to 6 characters of uppercase letters and digits. Input by keyboard, by clicking on-screen keys, or by gamepad. Enter/OK confirms, Esc/SKIP skips, and it skips automatically if untouched for 20 seconds. Names that match a short list of banned words are refused. The name is shown on the leaderboard and the result card, and is also sent to the world ranking (`OnlineBoard.SubmitName`, implemented by another session). It can be turned off with `nameEntry` in `booth.json`.
- Things fixed in the image check: the collision flash was too big and hid the falling figure / the backdrop of the name entry was too thin and the result screen behind showed through, making it hard to read (colors are blended in linear space, so it looks thinner than the opacity number suggests) / the announcer subtitles overlapped the legend on the result screen.
- Check: 35 EditMode tests and 25 PlayMode tests passed (2 EditMode and 4 PlayMode of them are check-only tests in the copy. The repository's tests are 33 EditMode and 21 PlayMode). The new tests cover: all audio files can be loaded; a collision produces the effects and the crowd reaction, and droplets become marks on the floor; name entry (keyboard, on-screen keys, skipping, not shown for runs with no delivery); configuration; and name validation. Images were looked at for the moment right after a collision, the marks on the floor, the subtitles, the name entry screen, and the leaderboard with names.
- The browser build and the Windows build were exported again and put in `Builds` (the browser build is about 30.5 MB in total, of which the data is about 17.5 MB. It grew from about 22 MB last time by the amount of the music, crowd and announcer audio). It was checked that the Windows build launches without exceptions, and that the browser build runs on a local server from the title screen to the start of play with no loading failures (both silent).
- Not checked: everything about how the sound sounds (the mood and emotion of the announcer voice, the cut points of the crowd reactions, the self-made sound effects, the volume balance). The browser build was not operated as far as actually colliding or entering a name. Sending the name to the world ranking was not checked with actual communication with the server.

## 2026-12-26 Announcer small talk, default name YOU, jump with Space

Used: the Air agent inside Rider, Unity 6000.1.3f1 (batch runs on the copy of the project, silent), Python, Pocket TTS, faster-whisper.

- Requests from the developer: "Jokes and small talk from the announcer ('What do you think that drink is?', 'Isn't the connection laggy?')." "Make the default name YOU, and start from empty once typing begins. If OK is pressed as is, register as YOU." "A jump with Space, even if it has no purpose."
- Small talk (`Announcer.cs`, `GameShow.cs`): 18 lines were added (8 small talk, 6 about the connection, 4 remarks on jumping. 66 in total). When the announcer has been silent for 4 seconds or more, the player is not fallen, and it is before the last 14 seconds, it says 1 line every 12 to 18 seconds. At ping 150 and above, half are about the connection. Event lines take priority, and small talk is cut off partway. Line selection was changed so that the same line does not come up again until all have been used once.
- The voice was made the same way as last time (`Tools/make_voice.py`, 8 ways each, recognition with large-v3). For 1 line ("Nice jump! Totally necessary."), the first half could not be recognized in any of the 8, so it was reworded and remade. All 66 were recognized exactly as the line.
- Name entry (`NameEntry.cs`): when it opens, YOU is filled in on a yellow tag. OK registers it as is, the first character typed starts over from empty, and 1 press of DEL deletes it all at once. If untouched for 20 seconds, it closes without a name as before.
- Jump (`PlayerRunner.cs`, `Character.cs`, `GameShow.cs`): Space (A on a gamepad). Only the visuals are lifted by 0.62 m; the collider and the speed do not change (it is neither an advantage nor a disadvantage). Because it is a body movement, the jump is delayed by the ping amount like the other controls. Input during packet loss does not arrive. While in the air, the character tucks the knees and raises the free hand. The sound was made with `Tools/make_sfx.py` (`jump.ogg`).
- Check: 35 EditMode tests and 27 PlayMode tests passed (2 EditMode and 4 PlayMode of them are check-only tests in the copy. The repository's tests are 33 EditMode and 23 PlayMode). The new tests cover: pressing OK without typing registers YOU; DEL deletes YOU all at once; and for Space, the jump is delayed by the ping amount, the collider body stays on the floor, nothing is spilled, and the announcer makes a remark. Images were looked at for the jumping figure, the small talk subtitles, and the name entry with YOU filled in.
- The browser build (about 31.2 MB in total) and the Windows build were exported again and put in `Builds`. It was checked that the Windows build launches without exceptions. The browser build was opened on a local server, and it was checked that after starting play and pressing Space the character jumps, the announcer subtitles appear, and no errors occur (silent).
- Not checked: how the sound sounds (the tone of the small talk voice, the jump sound, whether the small talk is too frequent). How the jump feels is unknown, because it has not been played.

## 2026-12-26 Checking against the rules, preparing for release, just-for-fun elements (a cat, a ball, one-liners while fallen)

Used: the Air agent inside Rider, Chrome (reading the rules and license pages), curl, Python, dotnet (checking that the C# compiles), Unity CLI 1.4.0 (`unity test` and `unity build`. Installed partway through this section), Unity 6000.1.3f1 (the copy of the project, silent).

- Requests from the developer: "The announcer voice can stay as it is if it is OK under the rules. It would be painful to be told off later, so please check everything now, with evidence." "Show 'Your controller is probably working normally' while fallen, and add just-for-fun elements that might get talked about on social media, such as a cat or a ball. Without changing the current balance."
- What was read (2026-12-26): the hackathon's Official Rules, Submission Specifics, Resources and Updates (https://cloud9.devpost.com/ ). 13 Freesound pages, 2 OpenGameArt pages, 9 Poly Pizza pages (all still shown as CC0). 3 Kenney License.txt files, the OFL for Barlow Condensed, Kyutai's model card and voice list, the texts of CC BY 4.0 and CC0, the consumer terms of the AI agent's provider, and Unity's Editor Software Terms and Terms of Service.
- Result of the check: the asset licenses, the time of creation (the project was created on 2026-12-25, within the submission period), and the fact that no Riot, Cloud9 or JetBrains names or art are used (the README only mentions the event name) were in line with the rules. For the announcer voice, the model is CC BY 4.0 and attribution is required, but the rules allow third-party assets "if you hold the rights and licenses", and the attribution is in `CREDITS.md`, `README.md` and `ThirdParty/Voice-NOTICE.txt`.
- Things fixed:
  - There was no `.gitignore`, so one was made (it excludes `Library`, `Temp`, `Logs`, `obj`, `UserSettings`, `Builds`, the generated `*.csproj`, the folders of documents for agents placed by Unity's tooling, and the unused template leftovers `Assets/TutorialInfo` and `Assets/Readme.asset`). `.idea` is included (personal files are excluded by Rider's own `.gitignore`).
  - `CREDITS.md` was made English (the rules say submissions must be in English or come with an English translation). The Japanese version is `CREDITS_ja.md`. The notice required by Unity's terms (made with Unity) and a note on the "QR Code" trademark were added.
  - Copies of `LICENSE`, `CREDITS.md` and `ThirdParty/` were put in the distribution folders (`Builds/WebGL/licenses`, `Builds/Windows/licenses`).
  - The local folder locations written in `docs/SHARE_GUIDE_ja.md` were changed to paths relative to the project.
- Unity's terms: the Terms of Service revised on 2026-11-16 had a clause (17.2 (ff); the definition is in Section 26) saying that operating Unity from an AI agent or the command line is limited to "Authorized Agentic Access" (routes designated by Unity, such as Unity CLI). Until then, this agent had been launching `Unity.exe` directly in batch mode to run tests and builds. Whether this way of launching falls under the routes the clause refers to can be read either way, so launching from the agent was stopped and the developer was asked. The developer's decision was "install Unity CLI". Unity's official installer (https://unity.com/install.ps1 ) was read and then run, and Unity CLI 1.4.0 was installed (signed by Unity. The additional setup for agents was skipped). From then on, tests are run with `unity test` and builds with `unity build`. In the meantime, compile checks were done with `dotnet build`.
- Just-for-fun elements (`Mischief.cs`, `Hud.cs`, `GameShow.cs`):
  - At the moment of a fall, a help-desk-style one-liner is shown on screen (11 kinds, such as "YOUR CONTROLLER IS PROBABLY FINE." The same one does not appear again until all have been used once). It appears just above the announcer subtitles, in the same style.
  - Cat: a cat made by combining boxes sometimes crosses the venue. If the player runs to within 1.5 m, it jumps up and runs away. When the player falls, it comes over, sits and watches.
  - Beach ball: it can be kicked by touching it. It bounces off walls, boxes and people. Kicking it scores 0 points.
  - Neither the cat nor the ball has a collider. They do not touch the player's position, speed, drink or time, and they use a random number source separate from the game itself. Everything can be removed with `"mischief": false` in `booth.json`.
- The look was checked by exporting images in the copy of the project. The first cat had eyes blown out to white with no pupils, and its fur color was dark, so pupils, a white muzzle, sock markings and a tail tip were added and the color was made brighter. The one-liner was at first shown just above the announcer subtitles, but it overlapped the fallen body, so it was moved up (to position 212 of a screen height of 720). The cat was made to walk over to the fallen person, but it did not arrive before the person got up, so it was made to run over and stay seated for 1.6 seconds even after the person gets up. The hind legs, which pointed the wrong way when sitting, were also fixed.
- Ranking destination (a request from the session in charge of the website): `rankingUrl` was added to `booth.json` (`BoothConfig.cs`, `OnlineBoard.cs`). Only values starting with `https://` are accepted. If it is set, that address is used instead of `api/ranking.php` in the same location as the page, and the top entries are loaded again. Replies that arrive late from the destination used before the change are discarded.
- Author name: the developer decided on "Subara3". It was put in the copyright holder name in `LICENSE` and in the company name of the exported game (`BuildScript.cs`. Until then it was still the template's "Unity Technologies"). The Windows build's save folder changes to `%USERPROFILE%\AppData\LocalLow\Subara3\Server Lag\`.
- Check: via Unity CLI, 35 EditMode tests and 32 PlayMode tests passed (2 EditMode and 5 PlayMode of them are check-only tests in the copy. The repository's tests are 33 EditMode and 27 PlayMode). The new tests are 4 PlayMode tests: a one-liner appears on a fall / the ball can be kicked but has no collider and nothing happens to the player / the cat comes to look on a fall and jumps away when approached / the just-for-fun elements can be removed by configuration.
- Export: the browser build (about 32.7 MB, 0 errors) and the Windows build (0 errors) were exported with `unity build`. The Windows build was run for 12 seconds with no window and no sound, and it was checked that there were no exceptions in the log and that the author name was Subara3 (`PingGame_Data/app.info`). The browser build was served on a local server and opened silent (`?mute=1`) in Chrome, and it was checked that the title screen, the start, the one-liner on a fall, the ball and the result screen appeared, and that there were no errors in the console. A `licenses` folder (`LICENSE`, `CREDITS.md`, `ThirdParty/`) was put in both exports. The Windows build's `*_BurstDebugInformation_DoNotShip` folder was removed from the distribution.
- For itch.io: `Builds/itch/server-lag-itch.zip` (about 32 MB, with `index.html` at the top level). The contents are the same as the browser build, with only `rankingUrl` in `booth.json` filled in. It has not been uploaded.
- Where it is hosted: by the developer's decision, the main location is the developer's own site, and itch.io is a copy. Reading the site's game list (`game.php`) showed that games are placed under `freegame/`, so the location was set to `https://subara3.com/freegame/server-lag/`. The world ranking was also moved to the same location, by the developer's decision (`https://subara3.com/freegame/server-lag/api/ranking.php`). The move on the server side was done by the session in charge of the website. After that, the new address was checked with a read-only request, and there was a response (0 records). The game itself has not been uploaded yet.
- `Tools/package_builds.py` was written. From the exported `Builds/WebGL` and `Builds/Windows`, it makes the folder for the site (`Builds/site/server-lag/`), the zip for itch.io, and the zip of the Windows build. The only differences are the 2 lines `shareUrl` and `rankingUrl` in `booth.json`. The itch.io zip made by hand earlier was remade with this.
- Template leftovers: with the developer's consent, the unused items that came with the Unity template (`Assets/TutorialInfo/`, `Assets/Readme.asset`, `Assets/Scenes/SampleScene.unity`) were deleted, and they were also removed from the scene list in the build settings and from `.gitignore`. Before deleting, a GUID search confirmed that nothing else referenced them.
- Startup logo: by the developer's decision, it was set so that the Unity startup logo is not shown (`ProjectSettings.asset`, and `BuildScript.cs`, which sets it again on every export).
- Making the venue look bigger: from the developer, "The venue looks small. Can that be covered up with camera work or rendering?" Looking at images, the audience seating was only 6 low rows, and outside and above it was empty dark space. The size of the play area (28 m × 18 m) and the colliders were not changed, and an outer bowl was added in `StageSet.cs`. It has upper-tier seating (9 rows, surrounding the venue in an octagon. The spectators are merged into low-vertex clusters, so each section takes only a few draw calls), a glowing strip on the front-row railing (its color changes with the ping), lights on the outer wall and aisles, a roof truss and lights at a height of 19 m, light beams falling from the roof onto the lower-tier seating, and camera flashes in the upper tier (they all flash right after a delivery. They do not touch the gameplay random numbers). The title screen camera now circles from 8.5 m further back and at a lower angle than before (`OrbitCamera.cs`). The camera during play was not changed.
- What was checked in images: on the title screen the view reaches the upper tier and the roof; on the play screen the dark band above the lower-tier seating is filled by the upper tier; and on the result screen (from directly overhead) the upper tier falls outside the text bands and does not hide the running trails. At first the light beams from the roof made the screen whitish, so they were made thinner and fainter.
- Esc menu: from the developer, "In case someone starts by mistake, it would be good to be able to quit with Esc and to choose things like volume in settings." `PauseMenu.cs` was added. Pressing Esc (Back on a gamepad) during play stops time, and RESUME, VOLUME, LOOK SPEED and QUIT TO TITLE can be chosen. A run that is quit is not recorded on the leaderboard or the world ranking. It can also be opened on the title and result screens (settings only). If it is untouched for 40 seconds, a run in progress returns to the title (for when it is left alone at the booth). The volume (0 to 10) and the look speed (0.4x to 2.2x) are remembered on the next launch. The volume is multiplied with the booth setting (`volume` in `booth.json`).
- In a browser, Esc is first used to release the mouse cursor, and sometimes does not reach the page as a key. So, during play, if a cursor that had been captured for 1 second or more is released, it is treated as Esc having been pressed (`UpdatePause` in `GameShow.cs`).
- Both the delay record and the clock count in in-game time, so the input delay is not used up while paused (a test confirmed that neither the clock nor the body moves while paused).
- Tests: 3 were added to PlayMode (Esc pauses and closing the menu resumes / quitting from the menu returns to the title and is not recorded / the volume and look speed can be changed). Via Unity CLI, 35 EditMode tests and 35 PlayMode tests passed (the repository's tests are 33 EditMode and 30 PlayMode). The look of the menu was checked by exporting images.
- Builds (the version with the wider-looking venue and the Esc menu, through the Unity CLI): the browser build succeeded (32,655,531 bytes, 0 errors) and the Windows build succeeded (0 errors). The Windows build was run for 12 seconds with no sound and showed no exception. The browser build was opened with a local server and Chrome: the startup logo does not appear, Esc opens and closes the menu, and "QUIT TO TITLE" returns to the title screen. The distribution files (`Builds/site/server-lag` and the 2 zips) were remade with `Tools/package_builds.py`.
- What the browser check could not tell: the frame rate (the automated tab is in the background, where drawing is throttled to 1 or 2 frames per second, so it cannot be measured), and what happens when Esc is pressed while the mouse cursor is captured (the automated tab cannot capture the cursor, and one `WrongDocumentError` appears in the console). Both need a person with a real browser.
- A mistake during the check: in a browser build opened with the no-sound setting (`mute=1` in the address), the agent raised the volume by one step in the menu, and this removed the mute (10% volume for a few seconds). The agent set the volume back to 0 at once and closed the tab, changed the code so that the menu cannot produce sound while the no-sound setting is on (`silentCheck` in `GameShow.cs`), and built again.
- The company name and product name in the project settings were still the template's values (Unity Technologies / com.unity.template.urp-blank), so they were changed to `Subara3` / `Server Lag` (in builds, `BuildScript.cs` had already been setting these values).
- Preparing the submission: `DEVLOG_en.md` (the English translation of this log; the translation was given to another agent, and the number of lines and headings was checked against the original) and `docs/SUBMISSION.md` (the English text to paste into Devpost) were added. The address where the game can be played and a link to Releases were written at the top of the README.
- Video: from the developer, "It might be fun to make a video in the style of a live commentary, like 'what kind of game is this?'". The agent made a video of 1 minute 27 seconds without screen-recording software and without playing any sound on the machine (`Tools/video/`; how it was made is in `Tools/video/README.md`).
  - Footage: a PlayMode test (`TempVideo.cs`, placed only in the copy of the project and run through the Unity CLI) had the game's own bot (`Bot.cs`) play one run and wrote every frame as an image at 30 frames per second. The sound was written to a file with Unity's `AudioRenderer` (while it is recording, the speakers get silence). The test also recorded what happened in which frame (delivery, fall, teleport warning, packet loss, result).
  - The first take used the strongest bot, but it finished all 11 deliveries in 35 seconds and left no time for explanation. So 27 runs with no pictures and no sound were tried, and a setting close to a person was chosen (foresight 0.5, reaction 0.45 s). In the run that was used, the runner falls 9 times and the run ends at ping 640 with an empty glass (about 39 seconds).
  - Commentary: 21 lines for a play-by-play commentator (BYTE) and an analyst (PATCH) were written to match the record of events, and generated with the same speech synthesis as the in-game announcer (Kyutai Pocket TTS; the voices are marius and javert, both CC0 voice-donations). 4 to 5 takes of each line were made, and a take that the speech recognizer (faster-whisper large-v3) heard as written was chosen. The analyst reads slowly, so those lines were sped up 1.22 times without changing the pitch. In the video the in-game announcer is turned off (the voices would overlap).
  - Editing: with Python (Pillow), subtitles, a checklist (each rule gets a tick when it is explained) and frames around the ping and input-delay displays were drawn on every frame; the voices were mixed over the game sound (the game sound is lowered while someone speaks); ffmpeg encoded the mp4. The opening shows a fall from the same run at half speed. The end shows how it was made and where to get it.
  - What was checked: the finished sound was transcribed and all 21 lines can be understood. Loudness is -13.8 LUFS, peak -3.2 dB. Frames taken from the video were looked at for the position of subtitles and frames. The length is 87 seconds (the rules say under 3 minutes).
  - Not checked: how the voices and the mix actually sound (the agent cannot hear). The leaderboard names in the video (AAA, BOB) and the booth statistics are sample records. The video has not been uploaded to YouTube yet.
- Publication: following the developer's "then you can go ahead and submit", the public repository https://github.com/Subara3/server-lag was created on GitHub and the commits were pushed (the commit author is Subara3 with GitHub's private-email address; the AI agent is not listed as a co-author). GitHub recognized `LICENSE` as MIT. The Windows build's zip was published as release v1.0.0. git was not used during development, so the history starts at publication (what happened before is in this log).
- The browser build is public at https://subara3.com/freegame/server-lag/ (the upload was done by another session that looks after the site; the sizes of the uploaded files were checked against the last build).
- Not done yet (needs the developer): watching the video and uploading it to YouTube, and sending the Devpost form.
- Not checked: how it feels when played (how often the cat appears, how the ball bounces, whether the one-liners get tiresome). The actual communication with the server when the ranking destination is changed.

## 2026-12-26 Rider's refactorings and inspections, one water sound removed, the video made again

The developer read the submission text and said that "Junie was not used" and "Rider's refactorings and inspections were not used" was not good enough, and asked for them to be used now for the finish.

- Rider's refactorings (run on the open solution from the IDE tools of the Air session, `air-ide tool call execute_tool`)
  - Safe Delete: `Game.PauseBusy`, `Humanoid.AimHand`, `Humanoid.Has`, `Look.FitText`, `Look.FlatText`, `GrayBox.Lag` (six, all unused).
  - Change Signature: `dt` of `Mischief.PoseCat` and `alpha` of `Hud.DrawBoard` (both unused parameters). Applied after a preview showed no warnings; the two call sites of each were updated.
  - Extract Method: `ReadMouse` and `ReadGamepad` were extracted from `PauseMenu.Step`.
  - What did not work: after the second extraction Rider answered that `PauseMenu.cs` was "a file of 1 line", and refused the third extraction and a rename (it still worked on other files). `ReadKeyboard` was extracted by hand, and the rename was dropped.
- JetBrains code inspection (`jb inspectcode` of ReSharper Command Line Tools 2026.3.2, the same inspection engine as Rider; installed into the work folder)
  - First run: 830 findings. After the fixes in code: 788 (two more were fixed afterwards). After `.editorconfig` was added: 114.
  - Fixed in code: 16 places that turned a number or a date into text with the system's culture (the seconds on the result screen, the date of the day's ranking and others; on a German system it would have shown "12,5 S") now use the invariant culture. 12 shader properties set by name now use ids. 3 missing XML comments, 1 multiplication order, 1 unused using.
  - Settled by configuration: the 509 naming findings were the project's own style (private fields in camelCase without an underscore, local constants in PascalCase and so on). Two attempts to write it as naming rules in `.editorconfig` had no effect, so that inspection was turned off and the style was written in a comment. `new Type()` written in full (151) and one namespace for the project (12) were set the same way.
  - Looked at and left (114): "possible division by zero" on a count that is always at least 1, a sound file that is only used if present, 36 "can be private" and others. The reasons are in `docs/JUNIE_CONSULT.md`.
- Junie: starting a Junie session from Rider was tried, but the IDE answered that it knows no agent "junie", so the agent could not start it. A brief for Junie (the inspection decisions and a review of the pause menu) was written to `docs/JUNIE_CONSULT.md`. Running Junie is a step for the developer.
- One test was added (Edit Mode: the look speed is set per step, and out-of-range values are clamped). The repository now has 34 Edit Mode and 30 Play Mode tests.
- One water sound was removed: another session, which looks after the site, reported that the page of `Sfx/wet.ogg` (Freesound 9508) has a comment saying it is a low-quality copy of a sound from a commercial library. The page was read and the comment is there (whether the comment is true was not checked). The page still shows CC0, but the sound was taken out to be safe, and the two remaining files were renamed (`wet_2` to `wet`, `wet_3` to `wet_2`). `CREDITS.md`, `CREDITS_ja.md`, `README.md`, `ThirdParty/Crowd-and-Water-NOTICE.txt` and `Tools/cut_crowd.py` were brought in line. The removed sound is still in the commits before this change and in the zip of release v1.0.0.
- The note on the fictional ads was corrected: the same session reported that RUBBERBAND (an energy drink in the game) has two lapsed United States registrations for clothing in a trademark listing site (not checked at the USPTO). "No trademark of the same name was found" became "none in the same line of business", and the two registrations are named.
- The video was made again, because the removed water sound could have been in it. The footage was captured again.
  - The first new capture ran while a code inspection was running. The real time per frame grew to 70 ms, the bot's run came out different (it delivered all eleven drinks), and the result screen returned to the title early. It was not used.
  - The capture that was used ran with nothing else running (9 crashes, the glass empty at ping 500). The run differs from the first video, so the line "Six forty!" was dropped, "Twenty percent left." was replaced with "The glass is almost empty." (a new take of the same synthetic voice, checked by transcription), and the times of the lines were set again from the event log. The video is 83 seconds long.
- Checks: through the Unity CLI with the sound off, 36 Edit Mode and 35 Play Mode tests passed (2 Edit Mode and 5 Play Mode of them are check-only tests in the copy). The browser build (32,620,292 bytes, 0 errors) and the Windows build (0 errors) were made again; the Windows build ran silently for 12 seconds with no exception. The packages (the site folder and two zips) and the copies of the licences were made again.
- Browser build check: the rebuilt site folder was opened in Chrome from a temporary local server with `?mute=1`. It loaded, the attract-mode run went on to ping 400, "SOUND OFF" was shown, and there was no exception (the console does record that three of Unity's built-in shaders are unsupported; none of them is the project's own). It was not played by hand, and not with the sound on.
- Not checked: that both water sounds play (by ear). How the voices and the mix of the video sound. Junie's review.
- The submission text (`docs/SUBMISSION.md`) got the "Methodology" section that the rules ask for, and a short statement of whose problem the game solves.
- An Air view: the "before and after" of the inspection was shown in the session view of Rider with `air-ide ui present` (as A2UI; this Rider was set not to show HTML pages). The first try failed because the machine was busy composing the video and the view did not start within 10 seconds. The second try was drawn, and its image is in `docs/air-view/`.
- Publication: the changes were pushed to the public repository, and the rebuilt Windows build was published as release v1.0.1. Release v1.0.0 was not deleted (it contains the removed water sound).

## 2026-12-26 Using Rider as far as it goes (second round: Extract Method, Rename, the formatter, inspections down to 20)

The developer said that using Rider's own features only a little on the last day should also be put right now, and to use them to the full. Rules for Junie were to be written as well.

- Rider's refactorings (through the IDE tools of the Air session). 21 in this round, 31 with the first round.
  - Extract Method, 14: `Hud.DrawResult` was split into four (119 lines to 41), `Hud.DrawTitle` into three (84 to 44), `Game.Update` into five (110 to 59), `Mischief.UpdateBall` into two (88 to 24). For blocks that leave the method early, Rider made the new method return bool and wrote `if (UpdateOutsideRun()) return;` at the call.
  - Rename, 3: `PauseMenu.Row.Look` to `LookSpeed` (refused in the first round, it went through this time), `Game.AskName` to `askName`, `Hud.ShowStats` to `showStats`. The last two are fields Unity saves in the scene, and Rider added `[FormerlySerializedAs]` by itself.
  - Safe Delete, 4: the unused overloads of `GrayBox.Box` and `GrayBox.Cylinder` (after a preview showed which one would go), then `GrayBox.Material` and its cache, which that had left unused.
  - What did not work: one extraction (`DrawChallengeBadge`) was reported as applied but was not in the file on disk. After that the file was checked after every call, and that one was applied again. `Tools/video/TempVideo.cs` is outside the solution, so the rename did not reach it and it was changed by hand.
- Rider's formatter (`jb cleanupcode`, profile "Built-in: Reformat Code")
  - With default settings it rewrote 42 files and added 1,664 lines (it wraps the long drawing calls and adds blank lines). This was not accepted as it was: the project's style was written into `.editorconfig` and the formatter was run four times (added lines 1,664, 582, 170, 168). The last 168 lines (one statement per line, comments at line ends in one column, braces of initializers) were taken as the formatter wanted. A run now changes nothing.
  - After "private is not written" was added to `.editorconfig`, the methods made by Rider's Extract Method came without `private`.
- JetBrains inspection (`jb inspectcode`): 114 findings to 20.
  - Fixed: 13 locals and parameters named `name`, `tag`, `light` or `renderer`, which hid members of Unity, were renamed. 26 constants, methods and properties that nothing outside their class uses are no longer public. Character ranges became patterns, null handling became `?.` and `??`, last elements `^1`, empty arrays `Array.Empty`, unused lambda parameters `_`.
  - The settings of the bot are written by the video capture test, which is outside the solution, so they were reported as never assigned. The class got JetBrains' `[PublicAPI]` annotation and a comment naming the caller.
  - The 20 that were left and the reasons are in the table in `AI_SHOWCASE.md`.
  - `Tools/inspect.py` was added. It runs the inspection, compares the count of each kind with `Tools/inspection-baseline.json`, and fails if a kind has grown.
- The agent's own mistake: a scripted rename (its own script, not Rider) also changed `name` in one object initializer. The compile error showed it, and it was put back.
- Junie: the project's rules were written to `.junie/guidelines.md` (what must not be broken, how to check a change, the code style). The brief `docs/JUNIE_CONSULT.md` was rewritten for the new results. Junie itself has still not been run.
- Checks: after the last change, 36 Edit Mode and 35 Play Mode tests passed through the Unity CLI with the sound off (2 Edit Mode and 5 Play Mode of them are check-only tests in the copy). The formatter changes nothing, and the inspection reports 20 findings.
- Builds: with the last code, the browser build (32,600,722 bytes, 0 errors) and the Windows build (0 errors) were made again through the Unity CLI. The Windows build ran silently for 12 seconds with no exception. The browser build was opened in Chrome from a temporary local server with `?mute=1`: the title screen, starting with a click, moving with W and the Esc menu (VOLUME shown as OFF, LOOK SPEED as 1.0X) were checked, with no exception. It was not checked with the sound on. The packages (the site folder and two zips) were made again.
- The Air view: the inspection page was shown again with the latest numbers (830, 114, 20), and the image and its description in `docs/air-view/` were replaced.
- Publication: the changes were pushed to the public repository and the Windows build was published as release v1.0.2. Starting a Junie session from the agent was tried once more and failed for the same reason (the IDE knows no agent "junie").

### Music and crowd in the video (2026-12-26)
- The owner suggested adding music and applause to the video. Only the sound was made again; the picture is the same.
- What was added is the crowd that the game already ships (CC0 cheers, applause and whistles, listed in `CREDITS.md`), at nine moments: the opening crash, the title, the start of the run, ping 500, the end of the run, before the last title, and the close. The music is the game's own recording, raised by 3.5 to 5 dB on the quiet title and result screens.
- While someone speaks, only the band shared with a voice (220 to 4500 Hz) is lowered much; the low and high bands stay.
- What went wrong: in the first mix the applause covered the lines, and the speech recogniser lost three of them (the one that says the game's name among them). The applause was moved into the gaps between lines and the crowd is lowered under the voices. The peak after AAC encoding rose to -0.3 dB, so the mix was lowered a little and the audio bitrate raised to 256k.
- Check: the recogniser heard every line (including "Server Lag" and "JetBrains Rider"). -14.6 LUFS, peak -1.6 dB, 83 seconds. Listening by ear was left to the owner.

### A change in wording, and installing Junie (2026-12-26)
- By the owner's decision, the public documents and the last card of the video no longer give the product name of the agent that ran in the Air session; they say "an AI coding agent". What they say about who did what is unchanged: the agent wrote the code, and the owner set the direction, played the builds and decided. The agent's instruction file was taken out of the repository (it stays on the owner's machine).
- The hackathon's Official Rules were read again (2026-12-26). A submission has to show the use of at least one JetBrains tool; the rules do not ask for the names of other tools.
- The video was drawn again with one line of the last card changed (same sound: -14.6 LUFS, 83 seconds). The copy of the credits in the packages was replaced, and the zip of release v1.0.2 was replaced.
- Junie: a session could again not be started from the Air session in Rider (`air-ide session start --agent junie` answers that the IDE knows no agent "junie"). The agent registry that Rider keeps lists Junie as a download from JetBrains' official repository (JetBrains/junie-acp-release), so Junie CLI 26.12.2 (4327.12, Windows, about 132 MB) was downloaded from there. Its SHA-256 matched the published one, and the executable is signed by JetBrains s.r.o. It was tried with `junie --help` and with a one-word task in an empty folder; the answer was that there is no authorization.
- Signing in is the owner's step, so a script was prepared that checks for a sign-in, opens Junie for it when there is none, and then gives Junie `docs/JUNIE_CONSULT.md` as its task; a window with it was opened. Opening a terminal tab in Rider for this (`air-ide terminal run`) was refused by the IDE, so an ordinary command window was used.
- With the owner's agreement, the same rewording was applied to the earlier commits (`git filter-branch`, run on a working copy) and the history was pushed again. The number of commits, their authors, dates and messages are the same, and the latest tree was checked to be identical to the one before. The old releases v1.0.0 and v1.0.1 (their zip contained the removed water sound) were deleted.

### The Junie review (2026-12-26)
- Junie CLI 26.12.2 (model `gpt-6.1-terra`, medium effort) ran a review with `docs/JUNIE_CONSULT.md` as its task. After the owner had signed in, an agent session started it from the command line (not from the Rider window). The run was read-only, and the only file Junie wrote is `docs/JUNIE_REVIEW.md`, which is kept unedited.
- What Junie reported: two confirmed bugs (the M key can turn the sound on in a run that was started silent; the booth settings allow a run of up to 170 seconds). No change of behaviour from Rider's 16 Extract Method refactorings. Of the 20 findings that were left, it agrees with 11 and accepts 9 with reservations. The inspection script `Tools/inspect.py` compared only counts. Seven questions about the pause menu. A candidate `.DotSettings` file for the naming rules, marked by Junie itself as not verified.
- Changed in response: `Tools/inspect.py` now records every finding (kind, file, text) and fails when a finding appears that is not in the record, even when the count is the same. The reason given for keeping `FadeRight` in the table of `AI_SHOWCASE.md` was wrong and was corrected.
- Not changed: the two bugs were checked against the code and are as reported; whether to change them has been put to the owner. The seven questions and the naming-rule candidate are open.
- By the owner's decision ("fix both"), the two bugs that Junie found were fixed. (1) During an automated run (batch mode) the output volume stays 0 whatever is chosen with the M key or the menu. In a run that started silent (an automated run, or `mute=1` in the address) the choice is not saved. Only the video recording tool can lift this, and only while the sound is being written to a file (`Game.AllowSoundForCapture`). (2) The upper limit of `timeLimit` in `booth.json` went from 170 seconds to 120.
- One of the earlier tests pressed M inside a batch run and checked that the volume came back (for two frames the volume was up). It was rewritten to check that the volume stays 0 and that nothing is saved.
- Checks: through the Unity CLI and silent, 36 Edit Mode and 35 Play Mode tests passed (34 and 30 of them are in the repository). The JetBrains inspection still reports 20 findings, and the script confirmed that none of them is new. Rider's formatter changed nothing.
- Builds: with the fixed code, the browser build (32,602,886 bytes, 0 errors) and the Windows build (0 errors) were made again through the Unity CLI. The Windows build ran silently for 12 seconds with no exception. The browser build was opened in Chrome from a temporary local server with `?mute=1`: the title, starting with a click, moving with W and the Esc menu were checked, with no exception. The M key was not pressed there (it would have made sound). The packages were made again and the Windows build was published as release v1.0.3.
- By the owner's decision, Junie was given an implementation task. The task is `docs/JUNIE_TASK.md` (two items that Junie's own review had raised) and Junie's report is `docs/JUNIE_CHANGES.md`. Junie CLI 26.12.2 was started from a command by the agent session.
  - What Junie wrote: ten Play Mode tests (a delivery on the frame the time runs out, the start, retry and demo transitions, the ball's cooldown and wall bounce, and the two fixes below), and two fixes in the pause menu (moving the mouse or clicking anywhere counts as activity; closing the menu by a direct call restores look input). The change is in `PauseMenu.cs`, `GameShow.cs` and `GrayBoxPlayTests.cs`.
  - The split: Junie does not start Unity (in this project only through the Unity CLI, on a copy, silent). The agent session compiled the change and ran the tests through the Unity CLI. On the first run 36 Edit Mode and 45 Play Mode tests passed. The JetBrains inspection failed: `Tools/inspect.py` reported five new findings (reflection in the tests with no null check). They were sent back to the same Junie session and fixed in about a minute. After that the inspection was back at 20, Rider's formatter changed nothing, and all tests passed again.
  - The repository now has 74 tests (34 Edit Mode, 40 Play Mode). The "64" on the last card of the video is the number at the time of recording; by the owner's decision the video is not made again.
  - Builds: the browser build (32,601,757 bytes, 0 errors) and the Windows build (0 errors) were made again through the Unity CLI. The Windows build ran silently for 12 seconds with no exception. The browser build was opened in Chrome from a temporary local server with `?mute=1`: the title, the start, the Esc menu, the selection following the mouse onto a row, the menu staying open after a click outside the rows, and RESUME returning to the run by a click were checked, with no exception. On the very first try the click on RESUME did not return to the run (the same steps were repeated twice and worked both times; the cause is not known; the check was done by automation, and a person with a real mouse has not checked it yet). The packages were made again and the Windows build was published as release v1.0.4.

## 2026-12-27

- Asked by the owner what would help before submitting, the agent looked at the finished video as contact sheets of frames and at the repository page, and proposed five things. The owner chose three: touch controls and a share card, a second cut of the video, and pictures for Devpost and GitHub.
- Touch controls. The QR code on the result card is scanned with a phone, and the game had no touch input. `TouchPad.cs` reads the touchscreen once a frame: a drag on the left half moves, a drag on the right half looks, a tap starts and retries, and a MENU button opens the pause menu. The pause menu and the name entry take taps. The title, the run and the result show touch instructions once a touch has been used (from the start on a phone). Four Play Mode tests were added with the Input System's test touchscreen.
- Found on the way: on the title screen the "SOUND OFF" label was drawn over today's ranking. It was moved to the bottom right.
- The browser page: Open Graph and Twitter card tags with `share.jpg` (1200x630, made from a capture of the title screen), `touch-action: none` on the game, and a notice to turn the phone sideways when it is held upright.
- Checks: through the Unity CLI and silent, 36 Edit Mode and 49 Play Mode tests passed (34 and 44 of them are in the repository, 78 in all). The JetBrains inspection reports 20 findings and the script confirmed that none is new. Rider's formatter changed nothing.
- Builds: the browser build (32,870,046 bytes, 0 errors) and the Windows build (0 errors) were made through the Unity CLI. The Windows build ran silently for 12 seconds with no exception. The browser build was opened in Chrome from a local server with `?mute=1`, and touch events were generated on the canvas from a script: a tap started the run, a drag on the left showed the stick and moved the runner, a drag on the right turned the camera, a tap on MENU opened the pause menu and a tap on RESUME closed it. The console showed no error.
- Not checked: a real phone. Speed, the turn-sideways notice, two fingers at once and the sound on a phone are unknown. The download is about 33 MB.
- The video, second cut (see `Tools/video/README.md`): the same recorded run, with four short pieces of it shown during the opening explanation, a small window that shows keys and body half a second apart at ping 500 (a second scripted Play Mode capture, `Tools/video/TempLagDemo.cs`), the picture moving in at each spill, and a 21-second card "HOW IT WAS BUILT" (Rider, the Air agent session, 31 refactorings, inspections 830 to 114 to 20, Junie's review and implementation). Four commentary lines were generated for it. The closing line was reworded after the transcription check did not recognise the game's name in the mix. Length 104 seconds, -14.6 LUFS. The last card now says 78 tests. The video was not played; it was checked as frames, by transcription and by loudness measurement.
- Pictures: `docs/media/` holds a title capture, five frames of the recorded run and a GIF of a fall. The README now starts with the title picture.
- The submission text (`docs/SUBMISSION.md`) was reorganised from the owner's draft so that it opens with what a booth sponsor gets (stopping passers-by, carrying the sponsor, sending players away with a card, running itself), and the JetBrains section now has one paragraph per tool. Statements that the repository does not support were reworded before they went in (the boards ship with made-up brands; ten of the tests were written by Junie, not in the Air session). The title and description for YouTube were added. A capture at ping 999 was added to `docs/media/`.
- The owner watched the second cut and approved publishing it. The owner chose the file in YouTube Studio (the file is larger than the agent's browser tool can pass); the agent entered the title, the description and the settings (public, not made for kids, no paid promotion, "no" to the altered-content question because no real person, real event or realistic scene is generated and the music is not AI-made) and published it: https://youtu.be/s5lxyN4QXno. The copyright check in Studio reported no issue. The public lookup of the address returns the title, so it can be seen without signing in.
