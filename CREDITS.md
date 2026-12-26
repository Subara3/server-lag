# CREDITS

Where every file in this repository that was not made for this project comes from, and under which licence.
A Japanese version of this file is in [CREDITS_ja.md](CREDITS_ja.md). Copies of the licence texts and the records of the checks are in [`ThirdParty/`](ThirdParty/).

Summary: everything third-party is CC0 except the font (SIL Open Font License 1.1). The announcer lines were generated for this project with a text-to-speech model whose licence is CC BY 4.0, and the model is credited below. No file comes from the Unity Asset Store or from a paid pack.

## Sound effects: Kenney (CC0)

- Source: Kenney (https://kenney.nl)
- Licence: Creative Commons Zero (CC0 1.0, https://creativecommons.org/publicdomain/zero/1.0/). Free for personal, educational and commercial use; credit is optional.
- The License.txt that came with each pack is copied into `ThirdParty/`.
- The files were renamed only. The sound was not edited.

| File (`Assets/Resources/Sfx/`) | Used for | Original file | Pack |
|---|---|---|---|
| `crash.ogg` `crash_2.ogg` `crash_3.ogg` | The player hits something | `impactPunch_heavy_000` to `002.ogg` | [Impact Sounds](https://kenney.nl/assets/impact-sounds) |
| `bonk.ogg` `bonk_2.ogg` `bonk_3.ogg` | A person is knocked over | `impactPunch_medium_000` to `002.ogg` | [Impact Sounds](https://kenney.nl/assets/impact-sounds) |
| `splash.ogg` `splash_2.ogg` `splash_3.ogg` | A drink is spilled (the glass falling) | `impactGlass_medium_000` to `002.ogg` | [Impact Sounds](https://kenney.nl/assets/impact-sounds) |
| `step.ogg` `step_2.ogg` `step_3.ogg` `step_4.ogg` `step_5.ogg` | Footsteps | `footstep_concrete_000` to `004.ogg` | [Impact Sounds](https://kenney.nl/assets/impact-sounds) |
| `deliver.ogg` | A drink is delivered | `confirmation_002.ogg` | [Interface Sounds](https://kenney.nl/assets/interface-sounds) |
| `tick.ogg` | Each second of the last ten | `tick_002.ogg` | [Interface Sounds](https://kenney.nl/assets/interface-sounds) |
| `warn.ogg` | Warning before a person teleports | `question_002.ogg` | [Interface Sounds](https://kenney.nl/assets/interface-sounds) |
| `pingup.ogg` `pingup_2.ogg` `pingup_3.ogg` | The ping goes up | `phaserDown1` to `3.ogg` | [Digital Audio](https://kenney.nl/assets/digital-audio) |
| `warp.ogg` `warp_2.ogg` `warp_3.ogg` | A person appears after teleporting | `phaseJump1` to `3.ogg` | [Digital Audio](https://kenney.nl/assets/digital-audio) |

## Font: Barlow Condensed (SIL Open Font License 1.1)

- Source: the Google Fonts repository (https://github.com/google/fonts/tree/main/ofl/barlowcondensed). Designed by Jeremy Tribby (The Barlow Project Authors, https://github.com/jpt/barlow).
- Licence: SIL Open Font License 1.1. The font may be bundled and redistributed with software; it may not be sold on its own. Full text: `ThirdParty/BarlowCondensed-OFL.txt`.
- The files were not modified. They stay under the OFL; the MIT licence of this repository does not apply to them.

| File (`Assets/Resources/Fonts/`) | Used for |
|---|---|
| `BarlowCondensed-ExtraBold.ttf` | Headings and numbers (title, PING, time, result, result card) |
| `BarlowCondensed-SemiBold.ttf` | Small text (hints, labels) |

## Character models and animations: Quaternius (CC0)

- Author: Quaternius (https://quaternius.com). The original packs are the "Ultimate Modular Men Pack" (https://quaternius.com/packs/ultimatemodularcharacters.html) and the "Ultimate Modular Women Pack" (https://quaternius.com/packs/ultimatemodularwomen.html). The author's pages say "License: CC0".
- Downloaded from: Poly Pizza (https://poly.pizza). On 2026-12-26 the author's own download folder (Google Drive) answered "quota exceeded", so the same models were taken one by one from Poly Pizza.
- Licence: Creative Commons Zero (CC0 1.0). Only models whose Poly Pizza page shows "CC0 1.0" and "Public Domain (CC0)" were used (three models from the same packs are shown there as CC-BY 3.0 and were left out). Record of the check: `ThirdParty/Quaternius-Characters-NOTICE.txt`. The nine pages were read again on 2026-12-26 and still show CC0.
- Changes: the GLB files were converted to FBX with Blender 3.5 (`Tools/convert_characters.py`). The four body meshes of each character were joined into one, and 10 of the 24 animations were kept in `Anims.fbx`, which all characters share. The game recolours clothes and skin at run time.

| File (`Assets/Resources/Characters/`) | Used for | Source page |
|---|---|---|
| `Business.fbx` | The runner who carries the drinks (the player) | [Business Man](https://poly.pizza/m/JFrLIKqvCH) |
| `Casual.fbx` | Crowd, seated players | [Casual Character](https://poly.pizza/m/kZ3DmIoGip) |
| `Hoodie.fbx` | Crowd, seated players | [Hoodie Character](https://poly.pizza/m/gKLBoRsyKe) |
| `CasualGirl.fbx` | Crowd, seated players | [Animated Woman](https://poly.pizza/m/qJ2gsTUBHL) |
| `Punk.fbx` | Crowd | [Punk](https://poly.pizza/m/BTALZymknF) |
| `PunkGirl.fbx` | Crowd | [Punk](https://poly.pizza/m/djXoqejw6w) |
| `Beach.fbx` | Crowd | [Beach Character](https://poly.pizza/m/DojKLcO34E) |
| `Worker.fbx` | Crowd | [Worker](https://poly.pizza/m/Yg2bQZO6Hj) |
| `Dress.fbx` | Crowd | [Animated Woman](https://poly.pizza/m/nIItLV9nxS) |
| `Anims.fbx` | Everybody's animations (idle, walk, run, wave and others) | The animations that came with [Casual Character](https://poly.pizza/m/kZ3DmIoGip) |

## Music, crowd murmur and cheers (CC0)

Downloaded on 2026-12-26 after checking that each page shows CC0 (Creative Commons Zero). Record of the check: `ThirdParty/Music-and-Crowd-NOTICE.txt`.

| File (`Assets/Resources/Music/`) | Used for | Original work | Author | Source |
|---|---|---|---|---|
| `play.ogg` | Music during a run | A Flawless Getaway (loop version) | vitalezzz | [OpenGameArt](https://opengameart.org/content/a-flawless-getaway) |
| `title.ogg` | Music on the title and result screens | Net Infiltration (loop version) | vitalezzz | [OpenGameArt](https://opengameart.org/content/net-infiltration) |
| `crowd.ogg` | Crowd murmur in the arena (looped) | Large Crowd Getting Seated in a Symphony Hall | timothyd4y | [Freesound](https://freesound.org/s/472608/) |
| `cheer.ogg` `cheer_2.ogg` | Cheer when a drink is delivered | Crowd Cheer II | FoolBoyMedia | [Freesound](https://freesound.org/s/397435/) |
| `cheer_long.ogg` | Cheer when every drink is delivered | Crowd Cheer II | FoolBoyMedia | [Freesound](https://freesound.org/s/397435/) |

Changes: the music was converted from the lossless versions (FLAC, WAV) to Ogg Vorbis, and `play.ogg` was lowered by 3 dB. The murmur is seconds 1 to 31 of the recording, with its end and start overlapped by 3 seconds into a seamless 27-second loop, lowered by 4 dB. The cheers are seconds 0.4 to 6.2 and 8.6 to 14.2 with fades at both ends (the second raised by 3 dB). The long cheer is the whole recording (20 seconds) with the last 6 seconds faded out.

The two Freesound items were made from the high-quality preview MP3 that each page offers (the original files need a login).

If these files are deleted, the game falls back to the music, murmur and cheers that it computes itself (see "Sounds made for this project" below).

## Crowd reactions and water sounds: Freesound (CC0)

Downloaded on 2026-12-26 after checking that each page shows CC0. Record of the check: `ThirdParty/Crowd-and-Water-NOTICE.txt`. The twelve Freesound pages used in this project were read again on 2026-12-26 and still show CC0.
Each file was cut from the high-quality preview MP3 on the page at the seconds listed below, faded at both ends and levelled (`Tools/cut_crowd.py`).

| File | Used for | Original work (seconds used) | Author | Source |
|---|---|---|---|---|
| `Crowd/ouch.ogg` `ouch_2` `ouch_3` `ouch_4` | The crowd groans at a crash | Crowd Ouch.wav (0.9–3.5, 6.9–9.7, 11.5–13.5, 15.3–17.7) | deleted_user_2104797 | [Freesound](https://freesound.org/s/324897/) |
| `Crowd/shock.ogg` | Every drink is spilled | Crowd shock.wav (0.55–3.45) | deleted_user_2104797 | [Freesound](https://freesound.org/s/324898/) |
| `Crowd/aww.ogg` | Same | aww.wav (0–2.0) | phmiller42 | [Freesound](https://freesound.org/s/124996/) |
| `Crowd/ooh.ogg` `ooh_2` to `ooh_5` | "Ooh" at a delivery or when the ping goes up | Crowd Ooohs and Ahhhs in Excitement (5.95–8.0, 0.05–1.6, 2.25–4.2, 11.25–13.1, 22.05–24.7) | noah0189 | [Freesound](https://freesound.org/s/264499/) |
| `Crowd/ooh_6.ogg` | Same | Group Ooh 2 (0.3–2.85) | CHallSmith | [Freesound](https://freesound.org/s/870651/) |
| `Crowd/applause.ogg` | Applause | cheering and clapping crowd 2 (0–6.5) | AlaskaRobotics | [Freesound](https://freesound.org/s/221567/) |
| `Crowd/applause_2.ogg` `applause_3.ogg` | Applause and cheering | applause cheer ext medium crowd enthusiastic whistling… (0–5.5, 9.5–15.0) | kyles | [Freesound](https://freesound.org/s/455659/) |
| `Crowd/whistle.ogg` `whistle_2.ogg` | Whistles | hits and whistling sequence.aiff (5.45–8.35, 11.25–12.95) | SoundCollectah | [Freesound](https://freesound.org/s/109748/) |
| `Sfx/wet.ogg` | Water sound when a drink splashes | Big Water Splash | qubodup | [Freesound](https://freesound.org/s/442773/) |
| `Sfx/wet_2.ogg` | Same | Splash | swordofkings128 | [Freesound](https://freesound.org/s/398032/) |

(The files are under `Assets/Resources/`.)

## Announcer voice: synthetic speech

The 66 announcer lines (`Assets/Resources/Voice/*.ogg`) are not recordings of a person. They were generated for this project with a text-to-speech model. The lines themselves were written for this game (`Lines` in `Assets/Scripts/Announcer.cs`).

- Model: **Pocket TTS** by Kyutai (https://github.com/kyutai-labs/pocket-tts). Weights: `kyutai/pocket-tts-without-voice-cloning` (https://huggingface.co/kyutai/pocket-tts-without-voice-cloning), licensed under **Creative Commons Attribution 4.0 International** (CC BY 4.0, https://creativecommons.org/licenses/by/4.0/). The model itself is not included in this repository; only audio generated with it is.
- Voice: the built-in voice "marius". The model card lists it as `kyutai/tts-voices`, `voice-donations/Selfie.wav`, a recording donated to Kyutai's Unmute Voice Donation Project. The `kyutai/tts-voices` page describes that folder as "licensed as CC0" (https://huggingface.co/kyutai/tts-voices, read on 2026-12-26). The donated recording is not included in this repository.
- The voice-cloning feature was not used, and the lines do not imitate or claim to be any real person. The model card's "Prohibited use" section (impersonation without consent, deception, unlawful or harmful content) was read on 2026-12-26; this use is none of those.
- How the files were made: `Tools/make_voice.py` generated six to eight takes of each line, transcribed every take with a speech recogniser (faster-whisper, large-v3), kept the takes that were heard as the written line, picked the loudest one that was not drawn out, trimmed the silence and levelled it.
- Attribution: because the model is CC BY 4.0, Kyutai is named here and in `README.md`. Record: `ThirdParty/Voice-NOTICE.txt`.
- `"commentary": false` in `booth.json` turns the announcer off. The game also runs without the `Assets/Resources/Voice/` folder.

## Ad boards in the arena (fictional)

The brands on the ad boards (LAGGER, PACKET LOSS PIZZA, PIGEON NET, HOTEL WI-FI CO., RUBBERBAND, AFK MATTRESS, DIAL-UP TELECOM, CTRL+Z INSURANCE) were invented for this game and have nothing to do with any real company or product. Their names, slogans and pictures are drawn by code (`Assets/Scripts/Ads.cs`); no image file is used. On 2026-12-26 a web search for each name found no company or trademark of the same name in the same line of business. For RUBBERBAND (an energy drink in the game), two lapsed United States registrations for clothing were found in a third-party trademark listing (serial numbers 86954232 and 75461967; not confirmed at the USPTO itself). This is not a formal trademark search.

## Other pictures and shapes

Apart from the character models above, no outside art is used. The arena, the distant crowd, the tray and glasses and the players' headsets are assembled by the code in `Assets/Scripts/` from Unity's built-in shapes (box, sphere, capsule, cylinder) and from computed meshes. Glow, drinks and interface shapes come from the shaders in `Assets/Resources/Shaders/`, written for this project. Some text inside the arena, such as on the big screen, uses the font built into Unity (LegacyRuntime.ttf). The QR code is computed by `Assets/Scripts/QrCode.cs` without any library. The simple stand-in character used when a model cannot be loaded is also built by code, and so are the cat and the beach ball (`Assets/Scripts/Mischief.cs`).

## Sounds made for this project

### Computed and saved as files

`Tools/make_sfx.py` computes the waveforms of these effects (no outside sound source). They are in `Assets/Resources/Sfx/`.

| File | Used for |
|---|---|
| `glitch.ogg` `glitch_2.ogg` `glitch_3.ogg` | The buzz when the ping goes up |
| `stutter.ogg` | Packet loss begins |
| `zap.ogg` `zap_2.ogg` | A person appears after teleporting (layered on the Kenney sound) |
| `sparkle.ogg` `sparkle_2.ogg` | A drink is delivered (layered on the Kenney sound) |
| `thump.ogg` | The low thud of a crash (layered on the Kenney sound) |
| `go.ogg` | A run starts |
| `fanfare.ogg` | A new number one of the day |
| `win.ogg` `lose.ogg` | Result screen (delivered something, delivered nothing) |
| `key.ogg` `key_2.ogg` `back.ogg` `ok.ogg` | Name entry: key, delete, confirm |
| `jump.ogg` | Jump |

### Computed when the game starts

These sounds use no audio file. Their waveforms are computed at start-up.

- Music (four layers: drums, bass, arpeggio, melody), crowd murmur and delivery cheer: `Assets/Scripts/Music.cs`. The files listed under "Music, crowd murmur and cheers" take priority; the computed versions play only if those files are deleted.
- The whoosh of a flying glass: `Assets/Scripts/Sfx.cs`. The result jingles are also computed there if `win.ogg` and `lose.ogg` are deleted.

## Engine and tools

- SERVER LAG was made with Unity®. Unity is a trademark or registered trademark of Unity Technologies. Copyright © 2005-2026 Unity Technologies. All rights reserved. The project settings under `ProjectSettings/` and `Assets/Settings/` and the packages named in `Packages/manifest.json` are Unity's and stay under Unity's terms; the MIT licence of this repository covers the code, shaders and documents written for this project.
- "QR Code" is a registered trademark of DENSO WAVE INCORPORATED.
- The code was written with JetBrains Rider and an AI coding agent in a JetBrains Air session. See `DEVLOG.md` and `AI_SHOWCASE.md`.
