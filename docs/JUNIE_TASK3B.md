# Task 3, second round

Your first version compiles. All 48 Edit Mode tests pass; Play Mode is still running. The other agent also looked at `audience.html` with made-up data. The states are right and names are shown as plain text. Three things come back.

## 1. The inspection does not pass

`python Tools/inspect.py` reports 28 findings where 20 are recorded. New ones, to be fixed in the code:

- `AudienceScreen.cs`: local variable `renderer` hides `Component.renderer`; property `DisplayCamera` can be private; property `OffscreenCamera` is never used; use an object initializer (2).
- `GrayBoxPlayTests.cs`: merge into pattern (2); string based property lookup is inefficient, use a property ID (2).
- `AudienceTests.cs`: arguments `crashes` and `lastDeliveryTime` repeat the default value.

Also remove the parameter `rankOutOf` of `AudienceState.Build` if nothing reads it.

## 2. The audience page must be readable from several metres away

At 16:9 the left half is mostly empty and the numbers are small, and the page does not look like the game.

- Use the game's own typeface, Barlow Condensed (OFL, already in `Assets/Resources/Fonts/`, licence in `ThirdParty/BarlowCondensed-OFL.txt`). Put the ExtraBold and SemiBold files next to the page in `Assets/WebGLTemplates/Booth/fonts/`, with `.meta` files and a copy of the licence text, and load them with `@font-face` from there. Same-origin files are allowed; this replaces the "no font" line of the first task. Keep Arial Narrow as the fallback.
- While someone plays: the ping number at least twice as large as now, and it changes colour with the ladder the way the ping display in `Hud.cs` does. `NEXT TO BEAT` in a yellow slab, with the name and the ping on their own line in type about as large as `TODAY'S BEST`, or larger.
- The table fills the height of its panel with eight rows; larger type.
- Idle: `YOUR TURN` is the largest thing on the left after the title.
- Bring the Windows screen (`AudienceScreen.DrawPage`) to the same layout and sizes, so that both versions look like one product.
- Keep the safe behaviour: `textContent` only, the stale state, the row limit, no other site.

## 3. The button disappears on laptops with a touch screen

`navigator.maxTouchPoints` is above zero on many Windows laptops that are used with a mouse. Decide by `matchMedia("(any-pointer: fine)")` instead: show the button if there is a mouse or touchpad, hide it on phones and tablets.

The rules of `docs/JUNIE_TASK3.md` still hold (no Unity, no sound, no commit, the same files plus the font files above). You may check the page in a headless browser as you did. Add a section "Second round" to `docs/JUNIE_CHANGES3.md`: what changed and what you could not check.
