# Running the game at a booth

This page is for the person who sets the game up at an event. Nothing here needs Unity.

## What a visitor does

1. Walks up. The title screen is showing; if nobody has touched the machine for a while, a demo run plays by itself.
2. Presses Space, clicks, or presses A / Start on a gamepad. The run starts at once, even in the middle of the demo.
3. Carries drinks to the lit seat. Every delivery makes the ping worse. A run takes two minutes at most.
4. Gets a result screen with today's rank and a result card. The card has a QR code that opens the browser version with "beat this run" as the target. On a phone the browser version is played by touch: drag on the left half to move, drag on the right half to look, tap to start, and a MENU button for the settings. Held upright, the page asks for the phone to be turned sideways.
5. If the run is in today's top five, a name screen opens: up to six letters or digits, typed on the keyboard or clicked on the on-screen keys. The name starts as `YOU`: OK (or Enter) keeps it, and the first key typed replaces it. SKIP (or Esc) leaves the run without a name. It closes by itself after 20 seconds without input.
6. Walks away. After 45 seconds without input the game goes back to the title screen for the next person.

Most visitors type nothing: runs are numbered (`RUN #17`), and only a top-five run is offered a name. A name is six characters at most, capital letters and digits only, and a short list of rude words is refused. It is stored in `ranking.json` on this machine and shown on the ranking and the result card; if the world ranking is switched on, the name is sent there too. Set `"nameEntry": false` to switch the name screen off.

## Keys for staff

| Key | What it does |
|---|---|
| M | Sound on / off. The choice is remembered the next time the game starts. |
| F2 | Booth stats: runs today, average run length, runs per hour, and how far people got. Works on the title and result screens. |
| F3 | Windows, title screen: opens the audience screen on the second monitor. Unity cannot close that display again without quitting the game. |
| C | Browser version only, on the result screen: downloads the result card as a PNG. |
| Esc | Opens the menu. In a run it stops the clock: RESUME, VOLUME, LOOK SPEED, QUIT TO TITLE. A run that is quit before it ended is not recorded; a run that had already ended counts, also when the player leaves before the result screen. If nobody touches the menu for 40 seconds, a paused run goes back to the title. Volume and look speed are remembered the next time the game starts. |

## Settings file: `booth.json`

Edit this file with any text editor, then restart the game (or reload the page).

- Windows version: `PingGame_Data/StreamingAssets/booth.json`
- Browser version: `StreamingAssets/booth.json` next to `index.html`

```json
{
  "eventName": "Sky Cup 2027",
  "sponsors": ["Acme Keyboards", "Nimbus Energy", "Volt"],
  "adImages": ["ads/wide1.png", "ads/wide2.png"],
  "bannerImages": ["ads/tall1.png"],
  "shareUrl": "https://example.com/ping-game/",
  "timeLimit": 90,
  "idleReturnSeconds": 30,
  "volume": 0.6,
  "muteDemo": true,
  "commentary": true,
  "nameEntry": true,
  "mischief": true,
  "audienceScreen": false
}
```

| Field | Meaning | If left empty or 0 |
|---|---|---|
| `eventName` | Shown in the title screen ticker and on the result card. Up to 40 characters. | "THE ARENA" in the ticker, nothing on the card. |
| `sponsors` | Names for the boards around the arena and the two banners beside the big screen. The game draws a simple ad for each name. Up to 12 names, 32 characters each. Long names are shrunk to fit. | The boards show the built-in ads for made-up brands (and one "YOUR LOGO HERE"). |
| `adImages` | Image files for the eight boards on the wall around the floor, in place of drawn ads. 8:1, for example 1024 x 128. PNG or JPG, in the `ads` folder next to `booth.json`. Up to 12. | Drawn ads (from `sponsors`, or the built-in ones). |
| `bannerImages` | Image files for the two big boards beside the screen. 14:15, for example 560 x 600. | Drawn ads. |
| `shareUrl` | Where the QR code on the result card points: the address of the browser version. | Browser version: its own address. Windows version: no QR code. |
| `timeLimit` | Length of one run in seconds. Kept between 30 and 120; a run is two minutes at most, and the world ranking takes 120-second runs only. | 120 seconds. |
| `idleReturnSeconds` | How long an untouched result screen stays before the title returns. | 45 seconds. |
| `volume` | Overall volume, from 0 (silent) to 1. | 1 when the line is left out. Note that 0 means silent. |
| `muteDemo` | `true` keeps the self-playing demo silent, so an empty booth is quiet. Sound returns when someone starts a run. | The demo plays with sound. |
| `commentary` | `false` turns the announcer's voice and its captions off. Crowd reactions and sound effects stay. | The announcer is on. |
| `rankingUrl` | Address of the world ranking, starting with `https://`. Use it when the game and the ranking live in different places (for example the game on itch.io and the ranking on your own server). | The browser version uses `api/ranking.php` next to its own page; the Windows version has no world ranking. |
| `nameEntry` | `false` never asks for a name; every run is a numbered run. | A top-five run is asked for a name. |
| `mischief` | `false` removes the extras that do not affect a run: the support-desk lines shown while the runner is down, the cat and the beach ball. | The extras are on. |
| `audienceScreen` | `true` opens the Windows audience screen on the second monitor at startup, if one is connected. | Off. |

The browser version also starts silent when `?mute=1` (or `&mute=1`) is added to its address. M still turns the sound on for that visit, but the choice is not saved.

Text is shown in capital letters. The fonts cover Latin letters, digits and common punctuation only.

## Audience screen

On Windows, connect the second monitor before starting the game and press F3 on the title screen, or set `audienceScreen` to `true`. If no second monitor is found, F3 briefly says so on the title screen. Restart the game to close the audience display.

In the browser version, use **AUDIENCE SCREEN** beside **FULLSCREEN**, then drag the new window to the other monitor and use its full-screen button. The button is hidden on touch devices. Keep both windows at the same origin and in the same browser profile; the screen uses the browser's local BroadcastChannel, not the network. A late-opened screen fills in on the next heartbeat. If messages stop for five seconds it says **WAITING FOR THE GAME** and keeps the last ranking. Browser privacy settings or a browser without BroadcastChannel can prevent the two windows from connecting.

## Where things are saved

- Today's ranking and the run counter: `ranking.json` in the game's save folder. On Windows that is `%USERPROFILE%\AppData\LocalLow\<company>\<product>\`. The browser version keeps it in the browser's storage for that site.
- Result cards (Windows version): the `cards` folder next to `ranking.json`, one PNG per run.

To start a clean ranking, close the game and delete `ranking.json`.

## Checklist before the doors open

- Sound: the music and crowd sounds are built into the game, so there is no separate audio file to lose. Set the volume on the machine or in `booth.json`; M turns it off.
- Sponsor images, if used: look at the boards once after starting. A file that cannot be read is skipped, and the drawn ads stay.
- Play one run to the end and scan the QR code on the result card with a phone.
- Press F2 once to see that the stats screen opens.
