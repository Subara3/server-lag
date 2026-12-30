# How SERVER LAG was built with Rider, Air and Junie

On the evening of 26 December, Junie reviewed this project and pointed out a hole in the script that checks its code. The hole was closed at 22:49. Junie then wrote ten tests and two fixes. Every test passed, and the script Junie had helped to tighten refused the change: five new findings. Junie fixed them, and the work was committed at 23:42.

SERVER LAG is a two-minute booth game made by one developer. An AI coding agent in a JetBrains Air session, running inside Rider, wrote most of the code. Junie reviewed it, set its naming rules and built its second screen. The JetBrains tools were used to decide which of that code was safe to keep.

```mermaid
flowchart LR
    D[Developer<br/>plays, decides] --> A[Agent in Air, inside Rider<br/>writes code and tests]
    A --> R[Rider refactorings<br/>36, called from Air]
    R --> G{Tests +<br/>JetBrains inspections}
    J[Junie<br/>reviews, fixes, builds] --> G
    G -- new finding --> A
    G -- new finding --> J
    G -- pass --> D
```

## Rider changed the structure of the code

The Air session gives the agent a command that runs Rider's own refactorings on the open solution. It used them 36 times: Extract Method 16, Safe Delete 10, Rename 8, Change Signature 2. The method that draws the result screen went from 119 lines to 41, and the main game loop from 110 to 59.

One of those calls, from the session log:

```
rename_refactoring --filePath Assets/Scripts/PauseMenu.cs --symbolName Row.Look --newName LookSpeed --preview true
{"ok":true,"applied":false,"affects":{"files":2,"callSites":8}, ... "conflicts":[]}
```

The agent read the preview (8 uses in 2 files, one of them a test file, no conflicts), then applied it. Rider also handled details that a text edit misses:

- A block taken out of the game loop could end the frame early. Rider made the new method return `bool` and wrote `if (UpdateOutsideRun()) return;` where the block had been.
- Unity saves some fields in the scene by name. When one was renamed, Rider added `[FormerlySerializedAs("AskName")]`, and the saved value was kept.

## Inspections decided what could stay

The first run of JetBrains inspections reported 830 findings. Sixteen of them were numbers and dates formatted with the computer's own regional settings: on a German booth PC, a time of 12.5 seconds would have appeared as "12,5 S". Those were fixed, the project's style was written down where Rider reads it, and the count is now 18, each with a written reason.

[`Tools/inspect.py`](Tools/inspect.py) compares every run with that list and fails if anything new appears. It checks every change, whoever wrote it: the Air session, Junie, or the separate agent session outside Rider that added the see-through copy of the player on 30 December.

![Inspection findings before and after, shown in the Air session view in Rider](docs/air-view/inspection-before-after.png)

## Junie reviewed the game and the check

Junie started read-only. It compared the refactored methods with the commit before them and confirmed that the behaviour was the same. It also found:

- the M key could turn the sound on in a run that was started silent;
- the booth settings accepted a run of 170 seconds, although the limit is two minutes;
- `inspect.py` counted findings by kind, so a new one could hide behind an old one that had been fixed.

All three were fixed the same evening. Then came the ten tests, the two fixes and the refusal described at the top.

The next day Junie took on the naming rules. That inspection had been switched off, because it reported 509 names that followed the project's own style. Junie wrote the style as rules that Rider reads and switched the inspection back on. In the same round it added three more tests and three fixes. The inspection found one name that really broke the rules, `Arena.Seat.cups`, and Rider's Rename corrected it together with its five uses.

## Junie built the second screen

A booth has a queue, and the queue needs something to watch. Junie built an audience screen for a second monitor: the player's live ping, the drink that is left, today's ranking and the score to beat next. It works without a network, in the browser and on Windows.

![The audience screen during a run, with sample names](docs/media/audience.jpg)

Junie delivered it with 16 tests, and all 100 tests in the project passed. The inspection reported 11 new findings, so it went back. The same note asked for numbers that can be read from several metres away, in the game's own typeface. The second round came back with the large ping display that the queue sees now, and two findings left. One was cleared in the final pass; the other, the name of a constant, is on the list of 18.

The project now has 106 automated tests, and all of them pass.

## See for yourself

| What | Where |
|---|---|
| Junie's review, unedited | [docs/JUNIE_REVIEW.md](docs/JUNIE_REVIEW.md) |
| The check made stricter, 22:49 | [`7e1b3c0`](https://github.com/Subara3/server-lag/commit/7e1b3c0) |
| Junie's ten tests and two fixes, 23:42 | [`3459362`](https://github.com/Subara3/server-lag/commit/3459362) |
| Long methods split with Rider | [`c0fdb1c`](https://github.com/Subara3/server-lag/commit/c0fdb1c) |
| Junie's naming rules, then Rider's Rename | [`2bbe781`](https://github.com/Subara3/server-lag/commit/2bbe781), [`6de81ce`](https://github.com/Subara3/server-lag/commit/6de81ce) |
| The audience screen, built by Junie | [`fde572a`](https://github.com/Subara3/server-lag/commit/fde572a) |
| The audience screen: task, what was sent back, Junie's report | [task](docs/JUNIE_TASK3.md), [second round](docs/JUNIE_TASK3B.md), [report](docs/JUNIE_CHANGES3.md) |
| Rules given to Junie | [.junie/guidelines.md](.junie/guidelines.md) |
| Every refactoring, finding and decision | [docs/AI_WORKFLOW_DETAILS.md](docs/AI_WORKFLOW_DETAILS.md), [DEVLOG_en.md](DEVLOG_en.md) |
