# How the video was made

The submission video was put together by the AI agent, without a screen recorder and without playing any sound on the machine.

1. `TempVideo.cs` is a Play Mode test. Copied into `Assets/Tests/PlayMode/` and run with `unity test --filter PingGame.Tests.TempVideo`, it plays one run with the game's own bot (`Bot.cs`, foresight 0.5, reaction 0.45 s) at a fixed 30 frames per second, and writes every frame as a JPEG. The game's sound is taken with Unity's `AudioRenderer`, which writes the mix to a file and sends silence to the speakers. The in-game announcer is switched off for the recording, because the video has its own commentary. The test also writes a log of what happened in which frame (deliveries, crashes, teleports, packet loss, result).
2. `make_commentary.py` generates the two commentators' lines with the same text-to-speech tool as the in-game announcer (`Tools/make_voice.py`, Kyutai Pocket TTS, voices "marius" and "javert", both CC0 voice donations). Each line is generated several times, every take is transcribed with a speech recogniser, and a take that was heard as the written line is kept.
3. `compose.py` places the lines on the timeline next to the events from the log, draws the subtitles, the checklist panel and the callouts on every frame, mixes the sound, and encodes the result with ffmpeg. The sound is the game's own recording (its music and crowd), raised on the quiet title and result screens, plus applause, cheers and whistles placed at nine moments (the opening crash, the title, the start of the run, ping 500, the end of the run, the last title, the close). These are the crowd recordings that the game already ships (CC0, listed in `CREDITS.md`); nothing else was added. While someone speaks, only the band that a voice uses is lowered much, so the beat of the music goes on under the commentary. `python compose.py audio` makes the sound again without drawing the frames again. The opening shot is a crash from the same run at half speed.
4. `listen.py` transcribes the finished sound track, to check that every line can still be understood over the game sound. The first mix with applause hid three lines from the recogniser (the game's name among them); the applause was moved into the gaps between lines and lowered under the voices until every line was heard again.

The work folder (frames, sound, takes) is given in the environment variable `SERVER_LAG_VIDEO_WORK`. The video file itself is not in the repository.

## The second cut (2026-12-27)

The first cut was looked at frame by frame, as contact sheets, and four weak points were written down: eleven of the first sixteen seconds were a still title screen; the delay itself could not be seen; nothing showed how JetBrains tools were used; and the runner was small on screen at the moment of each fall. The second cut uses the same recorded run and changes only the composition:

- While the commentators explain the game over the title, four short pieces of the run are shown instead ("IN THIS VIDEO").
- `TempLagDemo.cs` is a second Play Mode test: ping 500, an empty floor, and three scripted key presses (D, A, W). Its frames go to `lagdemo/` in the work folder and are shown in a small window with two rows of key caps, "YOU PRESS" and "BODY MOVES". The second row lights half a second after the first. The log of that test shows the same thing in numbers: a key goes down at 0.63 s and the body starts to move at 1.17 s.
- The picture moves in by 30 % for the half second around each fall that spills the drink.
- A 21-second card, "HOW IT WAS BUILT", is put in before the last title. Every number on it is from this repository: `AI_SHOWCASE.md`, `docs/JUNIE_REVIEW.md`, `docs/JUNIE_CHANGES.md`. The game's own title track plays under it. No screen of the IDE is shown, because none was recorded.
- Four lines were added to `make_commentary.py` (`j01` to `j03`, `f04`). `listen.py` did not recognise the game's name in the first version of the closing line once it was mixed, so the line was reworded and the game sound is lowered while it is spoken.

The result is 104 seconds long, at -14.6 LUFS.

## The third cut (2026-12-30)

The game had changed (the input ghost, a closer camera, the audience screen, no refill), so the run was recorded again. `compose.py` in this folder is the script of this cut; the earlier ones are in the git history.

- `TempVideo.cs` records 1920x1080 and also writes `audience.jsonl`: for each frame in which it changed, the data that the game sends to the audience screen. With `VIDEO_DRY=1` it writes only the log, to look for a run worth recording. The run in the video uses seed 1, foresight 0.8 and reaction 0.3.
- `audience.py` feeds that file to the real `audience.html` and photographs it, so both screens in the video show the same moment of the same run.
- The game fills the frame. The panel on the right is gone, and the subtitles are one line in a narrow band.
- The ghost is explained on one picture taken from the side by `TempCover.cs`, at ping 999. The same test takes the picture for the cover; `cover.py` puts the title on it. For the cover, the ghost is kept at full strength during the fall; in the game it fades out as you fall.

The result is 116 seconds long, at -14.8 LUFS.

## How it was made, in one minute (2026-12-30)

A second, separate video for `AI_SHOWCASE.md`: https://youtu.be/0iXBEGIxKWw. The scripts are in `workflow/`.

- `TempPromiseMovie.cs` runs, lets go of the key at ping 500 and films the ghost and the body from the side, once on the code before the fix and once after it. The ghost left behind is drawn stronger than in the game. In this take the body stops 0.51 m past the ghost before the fix and 0.13 m after it.
- The Rider rename is shown as text from the Air session log of 26 December, shortened where marked. It is not a recording of the IDE.
- `voice.py` makes the seven lines, `compose.py` draws the scenes and mixes the sound. The finished sound was transcribed to check that every line can be understood.
- Two chat assistants read the script as a judge and as someone who promotes the tools. The first script named the tools late and left out what Air and the audience screen were for; it was rewritten.

The result is 62 seconds long.
