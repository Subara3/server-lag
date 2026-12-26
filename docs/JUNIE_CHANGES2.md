# Task 2 changes

## Part A

- `Game.RecordFinishedRun` holds the former `BeginResult` recording, ranking, save and online-submission work, guarded by `LastRun`. `BeginResult` and `ReturnToTitle` both use it. Quitting an unfinished run does not record it. A finished run quit before the result is recorded with its default name, without showing the result or name entry.
- `Game.MakeResultCard` shares the card and QR creation between those paths. The card renders offscreen and does not depend on drawing the result screen; it is made on early quit too. A photo that has not yet been captured cannot appear on that card. Saving still follows the existing platform and `Leaderboard.Persist` rules.
- `Announcer.Update` waits while the menu is open during play or the pre-result delay; an already playing source is not stopped. Its existing unscaled-time expiry drops stale queued lines after closing. `Game.UpdateChat` and `Game.LateUpdate` do not schedule chat or the hurry line while paused. Music, crowd and result replay are unchanged.
- `PauseMenu.FinishClosing` restores both the previous time scale and the previous look-input state. `Close`, `Quit`, and `Game.OnDisable` share it. The game-over and browser pointer-lock decisions, the F2 staff shortcut, and the delivery-before-timeout ordering have short comments at their decision points.

Play Mode tests added to `GrayBoxPlayTests`:

- `終わった回を結果前にやめても一度だけ記録される`: early quit records a finished run once, produces a card without name entry, and does not duplicate a normally presented result. Existing `メニューからやめると題名へ戻り記録に残らない` covers the unfinished-run direction.
- `メニュー中は実況を始めず再開後に期限内の台詞だけ話す`: checks the busy period can end, no queued line or new chat starts while paused, and an expired line is discarded while an unexpired line starts on resume.
- `メニュー中に無効化すると元の時間と視点入力に戻る`: checks the original non-default time scale and both original look-input states when disabling the game.

## Part B

The candidate solution settings define camelCase field and PascalCase constant/static-readonly rules; no existing member was renamed. The naming inspection was enabled at suggestion severity for the following checks, but the default method rule also flags intentional Japanese test names. Because the goal of accepting the project's intentional names was not reached within five runs, `.editorconfig` is back to `none`; the candidate `ping-game.sln.DotSettings` remains for further work. The baseline was not updated. Rider's interactive effective settings and all positive/negative rule categories were not checked.

`Tools/inspect.py` was read first. `JB`, `OUT`, and `JBCACHE` below are the paths supplied for this task; SARIF files were written only under `OUT`. Commands used PowerShell, with `--format=Sarif --severity=SUGGESTION --no-build` on every inspection:

| Run | Output | Cache home | Result |
| --- | --- | --- | --- |
| 1 | `OUT/naming1.sarif` | `JBCACHE` | Exit 0; 130 findings, 53 naming. The existing cache returned many old default-rule diagnostics. |
| 2 | `OUT/naming2.sarif` | `JBCACHE` | Exit 0; 81 findings, 57 naming. Old-rule diagnostics persisted. The working tree was changing concurrently. |
| 3 | `OUT/naming3.sarif` | `JBCACHE/naming-fresh` | Exit 0; 41 findings, 17 naming: 14 existing names and all three probes. |
| 4 | `OUT/naming4.sarif` | `JBCACHE/naming-final` | Exit 0; 37 findings, 14 naming, no probes. Three other findings were in concurrently edited tests and were subsequently addressed. |
| 5 | `OUT/naming5.sarif` | `JBCACHE/naming-verification` | Exit 0; 34 findings: the 20 baseline findings and 14 naming findings. |

Runs 3–5 used fresh subdirectories under the supplied cache path, rather than the exact cache root specified in the task, to avoid deleting the existing cache and to eliminate its stale results. All five commands warned of duplicate asmdef project files and twice that the main Unity project could not be found. Each report was compared using `python Tools/inspect.py --sarif <output>`; each comparison exited 1 because it found new findings against the unchanged baseline. Run 5 had no new non-naming findings. The fallback change to `none` was not inspected again because the five-run limit had been reached.

The temporary probes were private instance fields `_speed` and `Speed` and a constant `maxCount` in `Assets/Scripts/Ads.cs`. Run 3 reported each at suggestion severity, suggesting `speed`, `speed` and `MaxCount` respectively; no other probe existed. The probes were removed before run 4. They were inadvertently present for runs 1–3, rather than only one run, while diagnosing the stale cache. Compliant existing field and constant names were not reported in the fresh-cache results, but individual positive probes for every category were not tested.

### Existing names reported by the fresh-cache runs

These nine fields conflict with the written camelCase field rule. In particular, the PascalCase public readonly fields may have been intended as an API convention; the owner should decide whether that warrants an exception before using Rider to rename them. No names were changed here.

- `Assets/Scripts/Ads.cs:88,90`: `Wide`, `Tall`.
- `Assets/Scripts/Arena.cs:25`: `Seats`.
- `Assets/Scripts/InputDelayLine.cs:14,15`: `Time`, `Dir`.
- `Assets/Scripts/Game.cs:55`: `Autopilot`.
- `Assets/Scripts/Character.cs:61,64`: `UseModels`, `ForceModel`.
- `Assets/Scripts/Leaderboard.cs:39`: `Persist`.

These five are intentional Japanese test method names; the default method rule is wrong for them, not the names:

- `Assets/Tests/EditMode/InputDelayLineTests.cs:64`: `pingが急に増えたら直前の入力を続ける`.
- `Assets/Tests/EditMode/ShareTests.cs:33`: `QRコードは長さに合った大きさで隅の目印がつく`.
- `Assets/Tests/PlayMode/GrayBoxPlayTests.cs:233`: `名前を打たずにOKを押すとYOUで登録される`.
- `Assets/Tests/PlayMode/GrayBoxPlayTests.cs:473`: `pingが低いうちは人がワープしない`.
- `Assets/Tests/PlayMode/GrayBoxPlayTests.cs:673`: `自動の確認では音を消して始まりMキーを押しても音は出ず設定にも残らない`.

### Additional existing names reported by runs 1–2

The union below comprises 46 additional names reported under stale cached default rules; fresh-cache runs accepted them. Their names follow the written style, so those cached rules were wrong. Lines are from the inspected snapshots.

- `Assets/Scripts/Impact.cs`: 18 `kind`; 19 `body`; 20 `renderer`; 21 `color`; 22 `speed`; 23 `age`, `life`, `size`, `spin`; 29 `pieces`; 30 `block`; 31 `ringMaterial`, `flashMaterial`, `sparkMaterial`, `splatMaterial`; 32 `eye`; 33 `splatCount`.
- `Assets/Scripts/Knockable.cs`: 27 `mode`; 28 `body`; 29 `standY`; 30 `timer`; 31 `fromPosition`, `toPosition`; 32 `fromRotation`, `toRotation`.
- `Assets/Scripts/PlayerRunner.cs`: 26 `game`; 27 `body`; 28 `capsule`; 29 `slick`, `rough`; 30 `tray`; 42 `character`; 43 `jumpTime`; 45 `lastVelocity`; 46 `timer`; 47 `stride`; 48 `getUpFromPosition`, `getUpToPosition`; 49 `getUpFromRotation`, `getUpToRotation`.
- `Assets/Scripts/Walker.cs`: 12 `body`; 13 `axis`; 14 `phase`; 15 `limit`; 16 `origin`.
- `Assets/Tests/EditMode/OnlineBoardTests.cs:10`: `Expected`.

## Not checked

Unity, the game, sound, builds, formatter and tests were not run as instructed. The new tests have not been compiled or run, including as pre-fix reproductions. Browser pointer lock, actual speech and card appearance/saving, and online submission on early quit need runtime verification by the other agent. `git diff --check` passed; no commit or publication was made.

## Part B, second round

The developer reported that the committed Part A compiles and passes 36 Edit Mode and 52 Play Mode tests, including the three new tests. The earlier sections describe the state and checks at the end of the first round, not the current naming settings.

- Updated `ping-game.sln.DotSettings` to require PascalCase for public readonly instance fields and public static mutable fields, retaining the existing rules for other fields and constants. Updated the naming comment in `.editorconfig` and the code-style line in `.junie/guidelines.md` to match.
- Changed `Game.Autopilot` from a field to an auto-property of the same name and type, retaining its comment. No existing member was renamed.
- Enabled `resharper_inconsistent_naming_highlighting = suggestion`, with a test-only `.editorconfig` section disabling it because test method names are intentional Japanese sentences.
- Used JetBrains Inspect Code 2026.3.2 and `python Tools/inspect.py --sarif` for two inspections, each with a fresh cache subfolder. SARIF was written under the supplied `OUT`; the baseline was not changed. Both inspections exited 0 and warned about duplicate asmdef project files and twice that the main Unity project could not be found.

| Run | Output | Cache home | Result |
| --- | --- | --- | --- |
| Probe | `OUT/round2-probes.sarif` | `JBCACHE/round2-probes` | Comparison exited 1: 27 findings. All five temporary naming probes were reported, plus `Arena.Seat.cups` and an unused-constant finding for the probe. |
| Final | `OUT/round2-final.sarif` | `JBCACHE/round2-final` | Comparison exited 1: 21 findings, the unchanged baseline of 20 plus `Arena.Seat.cups`. |

The temporary probes were in `Assets/Scripts/Ads.cs` for the first run only: private instance fields `_speed` and `Speed` were suggested as `speed`, constant `maxCount` as `MaxCount`, public readonly instance field `readonlyProbe` as `ReadonlyProbe`, and public static mutable field `staticProbe` as `StaticProbe`. They were removed before the final run. The previously reported public API names and Japanese test methods were not reported in either run.

The remaining finding is `Assets/Scripts/Arena.cs:20`, `Arena.Seat.cups`, a public readonly instance field. Its camelCase name conflicts with the newly specified PascalCase rule; the rule correctly reports it. Renaming it, suppressing the inspection outside tests, or changing the baseline would conflict with the instructions, so none was done. A developer decision on this additional field is needed to reach the no-new-findings goal. One of the three allowed inspections was not used.

Unity, the game, sound, builds, formatter and tests were not run in this round; the test results above were supplied by the developer. The auto-property has not been independently compiled or runtime-tested in this round. No commit or publication was made.