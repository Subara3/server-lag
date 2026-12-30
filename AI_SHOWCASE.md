# How Rider, Air and Junie built and checked SERVER LAG

[![Watch how it was made, one minute](docs/media/workflow-video.jpg)](https://youtu.be/0iXBEGIxKWw)

**[Watch it in one minute](https://youtu.be/0iXBEGIxKWw)**

In SERVER LAG, you carry drinks through an esports arena, and each delivery raises your ping, up to 999 ms. A blue ghost shows where your input says you should be, while your body follows with a delay.

On 30 December, Junie read the code and predicted which of the game's explanations would not match how it plays, before any test had run. The tests then found the ghost more than 25 cm out of place in 259 of 336 stops, although all 106 existing tests passed. After the fix, that happened in none of them.

## Who does what

| | Role |
|---|---|
| **Developer** | One person: the concept, play-testing, and every decision on feel, difficulty and what stays |
| **Agent in JetBrains Air, inside Rider** | Wrote most of the code and called 36 Rider refactorings from the session |
| **Rider** | Carried out those 36 refactorings, and provides the inspections that every change must pass |
| **Junie** | Reviewed the code, wrote the naming rules, built the second screen, and designed the check described next |
| **Test session** | A separate agent session: added the ghost, runs Unity, and compares every report with the raw output |

```mermaid
flowchart LR
    D[Developer<br/>plays, decides] --> A[Agent in Air, inside Rider<br/>writes code and tests]
    A --> R[Rider refactorings<br/>36, called from Air]
    R --> G{Tests +<br/>JetBrains inspections}
    J[Junie<br/>reviews, predicts, fixes, builds] --> G
    T[Test session<br/>runs Unity, checks reports] --> G
    G -- new finding --> A
    G -- new finding --> J
    G -- pass --> D
```

## Junie checked the game against its own explanations

Junie wrote its predictions first, then a test for each explanation. The same scenes were run before and after the fixes.

| What players are told | Junie's prediction | Before | After |
|---|---|---|---|
| The body stops where the ghost is | It will be off, especially when the ping rises | More than 25 cm off in **259 of 336** stops, 0.56 m at worst | **0 of 336** |
| New people and crates appear where you can still avoid them | Some will be unavoidable | Unavoidable in **20 of 800** scenes at ping 200 to 500 | **0 of 800** |
| After a teleport is announced, you can get out of the way | Sometimes impossible | Possible in all 221 completed scenes | same |
| If you release the keys when packet loss is announced, the body stops | Sometimes it will keep moving | It stopped in all 80 trials | same |
| There is always a route to the next seat | Almost always | Yes, in all 220 layouts | same |
| Three hard falls end the run | True, with exceptions | Yes, except in the short safe period after a fall or a delivery | The README now says so |

![The ghost where the keys were released, and the body after it stopped, before and after the fix](docs/media/ghost-before-after.jpg)

Two predictions led to fixes. The tests did not confirm the ones about teleports and packet loss, so that code stayed as it was.

Junie found both causes in the code. The ghost counted only the keys still on their way, while a running body needs about half a metre more to stop. New obstacles avoided the player's current position, but not the path the body was still going to run. Junie fixed both and wrote four tests that fail on the old code.

Junie's own work went through the same checks. The test session compared its report with the raw output and sent back a table whose figures were not in the measurements; now every row quotes its source. JetBrains inspections stopped the code at 31 findings, and Junie brought it back to 18.

## From Air, the agent used Rider's own refactorings

The agent in Air could preview a Rider refactoring before applying it. For one Rename, Rider answered: 8 uses in 2 files, one of them a test file, no conflicts. Then the agent applied it.

In all, the agent applied 36 Rider refactorings: 16 Extract Method, 10 Safe Delete, 8 Rename and 2 Change Signature. The method that draws the result screen went from 119 lines to 41, and the main game loop from 110 to 59. Two things Rider took care of on the way:

- A block taken out of the game loop could end the frame early. Rider made the new method return `bool` and wrote `if (UpdateOutsideRun()) return;` where the block had been.
- Unity saves some fields in the scene by name. When one was renamed, Rider added `[FormerlySerializedAs("AskName")]`, and the saved value was kept.

## Inspections decide whether a change can go in

On a German booth PC, a time of 12.5 seconds would have appeared as "12,5 S". JetBrains inspections found that, in sixteen places, among 830 findings on the first run. The list is now 18, each with a written reason.

[`Tools/inspect.py`](Tools/inspect.py) compares every run with that list and fails if anything new appears.

![Inspection findings before and after, shown in the Air session view in Rider](docs/air-view/inspection-before-after.png)

Junie made that script stricter. In its review it noticed that the script counted findings by kind, so a new one could hide behind an old one that had been fixed. That was closed at 22:49 on 26 December. Junie then wrote ten tests and two fixes, all tests passed, and the stricter script rejected the change for five new findings. Junie fixed them, and the change went in at 23:42.

Junie also wrote the project's naming style as rules that Rider reads, and switched the naming inspection on. It found one name that broke the rules, and Rider's Rename corrected it together with its five uses.

## Junie built the second screen

Junie built an audience screen for a second monitor: the player's live ping, the drink that is left, today's ranking and the score to beat next. It works without a network, in the browser and on Windows, and came with 16 tests. After a second round it had the large ping display that people in the queue can read from several metres away.

![The audience screen during a run, with sample names](docs/media/audience.jpg)

With the four tests from the ghost and obstacle fixes, the project now has 110 automated tests, and all of them pass.

## See for yourself

| What | Where |
|---|---|
| Junie's predictions, tests and report | [docs/JUNIE_CHANGES4.md](docs/JUNIE_CHANGES4.md) |
| What Junie was asked, in three rounds | [first](docs/JUNIE_TASK4.md), [second](docs/JUNIE_TASK4B.md), [third](docs/JUNIE_TASK4C.md) |
| Junie's review, unedited | [docs/JUNIE_REVIEW.md](docs/JUNIE_REVIEW.md) |
| The check made stricter, 22:49 | [`7e1b3c0`](https://github.com/Subara3/server-lag/commit/7e1b3c0) |
| Junie's ten tests and two fixes, 23:42 | [`3459362`](https://github.com/Subara3/server-lag/commit/3459362) |
| Long methods split with Rider | [`c0fdb1c`](https://github.com/Subara3/server-lag/commit/c0fdb1c) |
| Junie's naming rules, then Rider's Rename | [`2bbe781`](https://github.com/Subara3/server-lag/commit/2bbe781), [`6de81ce`](https://github.com/Subara3/server-lag/commit/6de81ce) |
| The audience screen, built by Junie | [`fde572a`](https://github.com/Subara3/server-lag/commit/fde572a) |
| The audience screen: task, what was sent back, Junie's report | [task](docs/JUNIE_TASK3.md), [second round](docs/JUNIE_TASK3B.md), [report](docs/JUNIE_CHANGES3.md) |
| Rules given to Junie | [.junie/guidelines.md](.junie/guidelines.md) |
| Every refactoring, finding and decision | [docs/AI_WORKFLOW_DETAILS.md](docs/AI_WORKFLOW_DETAILS.md), [DEVLOG_en.md](DEVLOG_en.md) |
