# How the video was made

The submission video was put together by the AI agent, without a screen recorder and without playing any sound on the machine.

1. `TempVideo.cs` is a Play Mode test. Copied into `Assets/Tests/PlayMode/` and run with `unity test --filter PingGame.Tests.TempVideo`, it plays one run with the game's own bot (`Bot.cs`, foresight 0.5, reaction 0.45 s) at a fixed 30 frames per second, and writes every frame as a JPEG. The game's sound is taken with Unity's `AudioRenderer`, which writes the mix to a file and sends silence to the speakers. The in-game announcer is switched off for the recording, because the video has its own commentary. The test also writes a log of what happened in which frame (deliveries, crashes, teleports, packet loss, result).
2. `make_commentary.py` generates the two commentators' lines with the same text-to-speech tool as the in-game announcer (`Tools/make_voice.py`, Kyutai Pocket TTS, voices "marius" and "javert", both CC0 voice donations). Each line is generated several times, every take is transcribed with a speech recogniser, and a take that was heard as the written line is kept.
3. `compose.py` places the lines on the timeline next to the events from the log, draws the subtitles, the checklist panel and the callouts on every frame, mixes the voices over the game sound (the game sound is lowered while someone speaks), and encodes the result with ffmpeg. The opening shot is a crash from the same run at half speed.
4. `listen.py` transcribes the finished sound track, to check that every line can still be understood over the game sound.

The work folder (frames, sound, takes) is given in the environment variable `SERVER_LAG_VIDEO_WORK`. The video file itself is not in the repository.
