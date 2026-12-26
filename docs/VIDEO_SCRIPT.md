# Video script (under 3 minutes)

## The video that was made (1:44)

A finished video exists, made by the AI agent in the style of an esports broadcast: two commentators ask "what kind of game is this?" and explain it over one run. How it was produced is in [Tools/video/README.md](../Tools/video/README.md). The run is played by the game's own bot, and the video says so on screen. The voices are synthetic.

| Time | On screen | Line |
|---|---|---|
| 0:00 | A crash from the run at half speed. | BYTE: "Ohh! And our runner let go of that key half a second ago!" |
| 0:05 | Title screen, then four short pieces of the run ("IN THIS VIDEO"). | BYTE: "Welcome to Server Lag! Patch, what kind of game is this?" PATCH: "Simple. You're the drink runner at an esports final. One job: get the drinks to the players." |
| 0:17 | The run starts at ping 20. | BYTE: "And we're off! First delivery at ping twenty. Easy." |
| 0:21 | Ping 100 to 200. The ping display and then the INPUT DELAY bar are framed. | PATCH: "Here's the catch. Every delivery makes your own ping worse." "The camera answers at once. Only your body obeys late." BYTE: "Look at that input delay bar! Those key presses are still on the way!" |
| 0:34 | Ping 300 to 500: teleport warnings, packet loss. | PATCH: "Past ping three hundred, the others lag too. Purple circle? Someone is teleporting in." BYTE: "Still standing! Barely!" "Packet loss! For a moment, the keys aren't even sent!" |
| 0:46 | Crashes and spills at ping 500, until the glass is empty. | PATCH: "Every crash spills the drink. Empty glass, game over." "The glass is almost empty." BYTE: "And it's all gone! What a run!" |
| 0:55 | Name entry, result screen with the replay, the card and the QR code, then the booth statistics. | PATCH: "Top five of the day? Put your name on the board." "The replay shows where your input was, and where you actually were." BYTE: "You leave with a result card, and a QR code that dares a friend to beat your ping!" PATCH: "And booth staff get the day's numbers on one key." |
| 1:12 | A card, "HOW IT WAS BUILT": inside JetBrains Rider; the Air agent session; 31 refactorings; inspection findings 830, 114, 20; then Junie's review, the two fixes, its ten tests and the hand-back. | BYTE: "So how was it built? All of it inside JetBrains Rider." PATCH: "An AI agent in an Air session wrote the code. Rider's refactorings and inspections cleaned it up. Eight hundred thirty findings, down to twenty." BYTE: "Then Junie reviewed it, found two real bugs, and wrote ten new tests itself!" |
| 1:33 | Title screen with a panel: made with, play address, source address. | BYTE: "This is Server Lag! Open source, and playable in your browser right now." PATCH: "Two minutes at the booth. No instructions needed." BYTE: "Thanks for watching!" |

From 0:25 to 0:34 a small window shows a second capture at ping 500 with two rows of key caps, "YOU PRESS" and "BODY MOVES"; the second row lights half a second after the first. The picture moves in at each fall that spills the drink.

A panel on the right ticks off each rule as it is explained. The leaderboard entries "AAA" and "BOB" and the booth statistics in the video are sample data.

## A script for recording by hand

The plan below was written first, for a video recorded by a person. It is kept as an alternative.

The rules ask for a public YouTube video shorter than three minutes that shows the project working. Judges may decide from the video and the text alone, so every claim in the description should be visible here.

Target length: 2:30. Record the game at 1920x1080 with game sound on. Speak in English, or leave it silent and put the lines below on screen as captions.

| Time | On screen | Line |
|---|---|---|
| 0:00 - 0:08 | Title screen, then the demo run starting by itself. | "This is a booth game for esports events. You have one job: bring the players their drinks." |
| 0:08 - 0:25 | Start a run. First delivery at ping 20, confetti, the crowd jumps. | "The first delivery is easy. Then your ping goes up. Every delivery, it goes up again." |
| 0:25 - 0:50 | Ping 100 to 200. Hold a direction, let go, and show the character still running. Point at the INPUT DELAY bar. | "The camera answers at once. Your body does not. What you press arrives late, and this bar shows what is still on the way." |
| 0:50 - 1:10 | A crash into a person: slow motion, the tray and glass fly, people fall over each other. | "Hit something and the drink spills. Empty glass, game over. Falling over is the point." |
| 1:10 - 1:30 | Ping 300: a person blinks, a purple circle shrinks, the person teleports. Dodge one. | "From ping 300 the other people lag too. They teleport, but the purple circle always warns you first, so you can learn to dodge." |
| 1:30 - 1:45 | Ping 400: the PACKET LOSS INCOMING bar, then the scanlines. | "From ping 400 there is packet loss. For a moment your keys are not sent. You get a warning for that as well." |
| 1:45 - 2:05 | The run ends. Result screen: replay of the two trails from above, rank, result card. Scan the QR code with a phone and show the browser version opening with the challenge. | "At the end you see where your input was and where you really were. You get today's rank and a card with a QR code. Scanning it opens the browser version and dares a friend to beat your run." |
| 2:05 - 2:20 | Press F2 for booth stats. Then show `booth.json` in a text editor and the sponsor boards with names. | "For the booth staff: stats for the day, sponsor names from a text file, and the game resets itself for the next visitor." |
| 2:20 - 2:30 | Rider with the project open, then the test run. | "Built in Unity with JetBrains Rider and an AI agent. The arena, the interface, the ads and the QR code are all generated by code; the people, the music and the sound are CC0 files in the repository." |

## Shots that are easy to miss

- The two trails on the result screen are the clearest picture of the idea. Hold on them for at least three seconds.
- Show one teleport that is dodged and one that is not.
- Show the ping number on the big screen inside the arena at least once.

## Before uploading

- The video must not show third-party trademarks, copyrighted music or other material the project has no right to use. The game's own music is CC0 (see CREDITS.md), and the brands on its ad boards are made up.
- Upload to YouTube as public and put the link on the Devpost page.
