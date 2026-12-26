# Junie review

## Scope and method

Read `docs/JUNIE_CONSULT.md`, `.junie/guidelines.md`, the pause and settings code and its callers, the extracted methods, the inspection table and baseline, relevant tests, `.editorconfig`, booth documentation and inspection script. The extracted code was also compared, by read-only Git diff, with pre-extraction revision `c74c0b5`. JetBrains documentation was consulted for naming settings. This is a static review, not evidence that the game or tools were run.

## Confirmed bugs

1. **Forced silence can be defeated by M.** `Assets/Scripts/Game.cs:197-201` enables `silentCheck` and starts muted for batch mode or `?mute=1`, but `Assets/Scripts/Game.cs:329-335` still handles M through `SetMuted`; `Assets/Scripts/Game.cs:112-124` changes listener volume and persists the mute choice without checking `silentCheck`. With nonzero configured volume and volume step, pressing M can make a batch run audible and overwrite the saved choice. The menu's volume safeguard alone does not prevent this (`Assets/Scripts/GameShow.cs:43-74`). Separate forced output silence from the user preference, never persist the forced state, and test M and menu changes in batch and URL-muted modes. The booth guide only promises a silent *start* for the URL (`docs/BOOTH.md:65`); continuous URL silence should be an explicit product decision, but automated runs are required to stay silent.
2. **A configured run can exceed the required 120 seconds.** `Assets/Scripts/BoothConfig.cs:82` accepts a `timeLimit` up to 170, `Assets/Scripts/Game.cs:696-699` applies it, and `Assets/Scripts/Game.cs:386` uses it for the end condition. This contradicts `.junie/guidelines.md:44` and `README.md:47`. The current test explicitly expects 170 (`Assets/Tests/EditMode/BoothTests.cs:8-20`), and the booth guide advertises it (`docs/BOOTH.md:56`). If the 120-second requirement is authoritative, cap the configured limit at 120 and update that test and the guide; this need not change the default difficulty tuning.

## Questions and risks, not confirmed player-facing bugs

- **What counts as menu activity?** Pointer movement only refreshes the idle timer when it changes the selected row, and clicks outside rows do not refresh it (`Assets/Scripts/PauseMenu.cs:194-213`). After 40 seconds without a counted action a paused run quits (`Assets/Scripts/PauseMenu.cs:125-134`), with a warning in the final ten seconds (`Assets/Scripts/PauseMenu.cs:320-327`). Should any deliberate mouse movement or click count?
- **Should a completed run be recorded before a quit?** During the post-end delay the menu offers a return to title (`Assets/Scripts/GameTuning.cs:53-55`, `Assets/Scripts/PauseMenu.cs:49-53,331-339`); quitting before `BeginResult` skips the record and online submission (`Assets/Scripts/Game.cs:398-405,617-636`). After `BeginResult`, it is already recorded. Clarify the intended rule.
- **How modal should the menu be?** Normal menu closure consumes the closing frame (`Assets/Scripts/GameShow.cs:100-108`), and the quit test checks that confirmation does not immediately start a run (`Assets/Tests/PlayMode/GrayBoxPlayTests.cs:696-704`). A *new* press on a later frame can start or retry (`Assets/Scripts/Game.cs:217-222,398-418`); whether it needs a debounce is a UX choice. F2 can also toggle staff stats behind the menu (`Assets/Scripts/Hud.cs:64-103`); F2 is a documented staff shortcut (`docs/BOOTH.md:16-23`), so this may be intentional.
- **Are direct close and disable supported lifecycle operations?** Opening sets `Orbit.inputOff`, and the ordinary `Step` path clears it (`Assets/Scripts/GameShow.cs:100-106`). A direct `Pause.Close()` does not clear it (`Assets/Scripts/PauseMenu.cs:61-79`), leaving look input blocked (`Assets/Scripts/OrbitCamera.cs:121-129`); a test calls it directly (`Assets/Tests/PlayMode/GrayBoxPlayTests.cs:751`), but no shipped-game caller was found. Similarly, disabling rather than destroying `Game` while paused leaves the menu unable to restore time scale (`Assets/Scripts/Game.cs:234-248`, `Assets/Scripts/PauseMenu.cs:54-55,61-67`); no normal path doing this was found. If these operations are supported, centralize cleanup and cover them.
- **What should pause freeze?** The game and scaled physics stop, but late commentary, real-time announcer processing, and result replay can continue (`Assets/Scripts/GameShow.cs:333-350`, `Assets/Scripts/Announcer.cs:106-110,122-137`, `Assets/Scripts/ReplayView.cs:73-81`). Decide whether presentation should continue.
- **Browser focus:** cursor unlock after a delay is interpreted as Escape (`Assets/Scripts/GameShow.cs:84-97`). Check focus loss and pointer-lock reacquisition in the browser before calling this a bug.
- **Expiry-frame delivery:** elapsed time advances before delivery is checked, but timeout follows delivery (`Assets/Scripts/Game.cs:359,380-386,538-553`). A final delivery on the expiry frame can win; the pre-extraction revision had the same order. Is that boundary intended?

Normal pause resume restores the captured time scale, and quit resets it (`Assets/Scripts/PauseMenu.cs:54-67`, `Assets/Scripts/Game.cs:591-601`). Normal volume and look changes are clamped, saved and loaded (`Assets/Scripts/GameShow.cs:43-74`); existing tests cover basic pause, quit and setting adjustments (`Assets/Tests/PlayMode/GrayBoxPlayTests.cs:657-751`). Persistence across an actual restart was not verified here.

## Extracted methods

No confirmed behavior change was found relative to `c74c0b5`; this comparison is not runtime verification.

- `Game.Update` preserves pause, state, input, delivery and timeout ordering (`Assets/Scripts/Game.cs:329-386`). `UpdateOutsideRun` and `UpdateDemo` return true to stop the *whole frame*, including one in which they start a run (`Assets/Scripts/Game.cs:398-444`); a name indicating that contract would be clearer. `RecordInput` also advances packet loss and reads jump (`Assets/Scripts/Game.cs:446-460`), so its name understates its effects.
- Title and result drawing retain their order and transform nesting (`Assets/Scripts/Hud.cs:240-338,821-959`); the omitted result-card scale remains 1 (`Assets/Scripts/Ui.cs:205-208`). `DrawTitleBoards` also draws the challenge (`Assets/Scripts/Hud.cs:320-337`); `DrawRankAndName` draws connection and rank information, not a player name (`Assets/Scripts/Hud.cs:876-902`). Consider names that reflect those contents.
- Ball kick, motion, rotation and cat-startle ordering is preserved (`Assets/Scripts/Mischief.cs:221-319`). `MoveBall` also mutates velocity and resolves collisions and bounds (`Assets/Scripts/Mischief.cs:279-319`); a more explicit name would help. The cuts are otherwise reasonable.

## The 20 remaining inspection findings

The decisions appear at `AI_SHOWCASE.md:96-108`. The baseline contains rule counts, not locations (`Tools/inspection-baseline.json:2-13`), and no saved SARIF was found: the three palette matches below are likely, not independently confirmed diagnostic locations. No gameplay defect was established among these findings.

| # | Finding and evidence | Decision |
|---|---|---|
| 1 | `StartDemo`, `Assets/Scripts/Game.cs:251-259,418-420` | Qualified: retaining a public check-script entry point is reasonable, but that external caller was not found. |
| 2 | `ApplyBooth`, `Assets/Scripts/Game.cs:202,693-707` | Qualified: same external-caller uncertainty. |
| 3 | `ApplyCamera`, `Assets/Scripts/Look.cs:407-408,448` | Qualified: same external-caller uncertainty. |
| 4 | `QueueJump`, `Assets/Scripts/GameShow.cs:292-300` | Qualified: same external-caller uncertainty. |
| 5 | `BigScreen.Eye`, `Assets/Scripts/BigScreen.cs:14-15,88-94` | Qualified: same external-caller uncertainty. |
| 6 | Likely `Hud.Cyan`, `Assets/Scripts/Hud.cs:22,141` | Qualified: public palette is an API choice, not a correctness requirement. |
| 7 | Likely `Hud.Purple`, `Assets/Scripts/Hud.cs:23,764-767` | Qualified: same palette tradeoff. |
| 8 | Likely `Look.DeepBlue`, `Assets/Scripts/Look.cs:24,125` | Qualified: same palette tradeoff. |
| 9 | Ads request, `Assets/Scripts/Ads.cs:436-456` | Agree: braces clearly scope disposal, including `continue`; a using declaration in that loop scope would also work. |
| 10 | Booth request, `Assets/Scripts/BoothConfig.cs:137-143,156` | Agree: braces clarify disposal before parsing; a declaration inside the existing block is equivalent. |
| 11 | Online request, `Assets/Scripts/OnlineBoard.cs:225-242` | Agree: braces make coroutine lifetime explicit; a method-scope declaration is equivalent here. |
| 12 | Explicit action type, `Assets/Scripts/Game.cs:208` | Agree: spelling out the default communicates intent. |
| 13 | Explicit test date, `Assets/Tests/EditMode/LeaderboardTests.cs:7,33-39` | Agree: useful in a date comparison test. |
| 14 | Possible zero divisor, `Assets/Scripts/NameEntry.cs:270-287` | Agree: successful indexing selects a button in the same row subsequently counted, so the divisor is positive. |
| 15 | Optional resource, `Assets/Scripts/Sfx.cs:59-67` | Agree: null is checked; the separately loaded `Music/crowd` (`Assets/Scripts/Music.cs:92,119-124`) is not that path. |
| 16 | Float equality, `Assets/Scripts/Ui.cs:58-63,411-419` | Agree: this compares a cached assignment, not approximate numeric results; initial NaN forces an update. |
| 17 | Redundant return, `Assets/Scripts/ResultCard.cs:145-152` | Agree: the WebGL body needs the null guard. |
| 18 | Unused parameter, `Assets/Scripts/ResultCard.cs:146-151` | Agree: the WebGL interop call uses it. |
| 19 | `FadeRight`, `Assets/Scripts/Ui.cs:22,264`, `Assets/Resources/Shaders/UiShape.shader:83-86` | Qualified: retaining a named shader capability is reasonable, but the stated numbering rationale is insufficient: later enum values are already explicit, so removing this member alone would not renumber them. |
| 20 | `Capsule` return, `Assets/Scripts/GrayBox.cs:37-55`, `Assets/Scripts/Character.cs:135,366` | Agree: consistent shape-helper API is reasonable even if current callers ignore it. |

## Naming rules: candidate and how to verify

`.editorconfig:12-21` currently turns the entire naming inspection off, so neither of the previous attempts can demonstrate enforcement while that setting remains `none`. The prior attempts are described at `docs/JUNIE_CONSULT.md:9-10`; their exact contents and effective settings were not available, so their failure cannot be diagnosed confidently.

JetBrains documents [EditorConfig naming rules](https://www.jetbrains.com/help/rider/Coding_Assistance__Naming_Style.html), but its [InspectCode documentation](https://www.jetbrains.com/help/resharper/InspectCode.html) specifically says naming rules for InspectCode are configured in `.DotSettings`. For the CLI, try a team-shared `ping-game.sln.DotSettings` next to the solution, rather than passing `.editorconfig` as a settings profile. The following is a **candidate**, in the actual DotSettings XML format, not a configuration verified in this installation. It includes the `camelCase` instance fields and `PascalCase` constants/static readonly fields required by `.junie/guidelines.md:34-35`; it also implements `.editorconfig:15`'s broader convention for mutable static fields. `Character.ForceModel` (`Assets/Scripts/Character.cs:64`) is an existing exception to that broader convention, not a reason to rename a serialized setting.

```xml
<wpf:ResourceDictionary xml:space="preserve" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" xmlns:s="clr-namespace:System;assembly=mscorlib" xmlns:wpf="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
  <s:String x:Key="/Default/CodeStyle/Naming/CSharpNaming/PredefinedNamingRules/=PrivateInstanceFields/@EntryIndexedValue">&lt;Policy Inspect="True" Prefix="" Suffix="" Style="aaBb" /&gt;</s:String>
  <s:String x:Key="/Default/CodeStyle/Naming/CSharpNaming/PredefinedNamingRules/=PublicFields/@EntryIndexedValue">&lt;Policy Inspect="True" Prefix="" Suffix="" Style="aaBb" /&gt;</s:String>
  <s:String x:Key="/Default/CodeStyle/Naming/CSharpNaming/PredefinedNamingRules/=PrivateStaticFields/@EntryIndexedValue">&lt;Policy Inspect="True" Prefix="" Suffix="" Style="aaBb" /&gt;</s:String>
  <s:String x:Key="/Default/CodeStyle/Naming/CSharpNaming/PredefinedNamingRules/=Constants/@EntryIndexedValue">&lt;Policy Inspect="True" Prefix="" Suffix="" Style="AaBb" /&gt;</s:String>
  <s:String x:Key="/Default/CodeStyle/Naming/CSharpNaming/PredefinedNamingRules/=PrivateConstants/@EntryIndexedValue">&lt;Policy Inspect="True" Prefix="" Suffix="" Style="AaBb" /&gt;</s:String>
  <s:String x:Key="/Default/CodeStyle/Naming/CSharpNaming/PredefinedNamingRules/=LocalConstants/@EntryIndexedValue">&lt;Policy Inspect="True" Prefix="" Suffix="" Style="AaBb" /&gt;</s:String>
  <s:String x:Key="/Default/CodeStyle/Naming/CSharpNaming/PredefinedNamingRules/=StaticReadonly/@EntryIndexedValue">&lt;Policy Inspect="True" Prefix="" Suffix="" Style="AaBb" /&gt;</s:String>
  <s:String x:Key="/Default/CodeStyle/Naming/CSharpNaming/PredefinedNamingRules/=PrivateStaticReadonly/@EntryIndexedValue">&lt;Policy Inspect="True" Prefix="" Suffix="" Style="AaBb" /&gt;</s:String>
  <s:String x:Key="/Default/CodeStyle/Naming/CSharpNaming/UserRules/=70345118_002D4b40_002D4ece_002D937c_002Dbbeb7a0b2e70/@EntryIndexedValue">&lt;Policy&gt;&lt;Descriptor Staticness="Static" AccessRightKinds="Protected, ProtectedInternal, Internal, Public, PrivateProtected" Description="Static fields (not private)"&gt;&lt;ElementKinds&gt;&lt;Kind Name="FIELD" /&gt;&lt;/ElementKinds&gt;&lt;/Descriptor&gt;&lt;Policy Inspect="True" Prefix="" Suffix="" Style="aaBb" /&gt;&lt;/Policy&gt;</s:String>
</wpf:ResourceDictionary>
```

Once permitted to make and check changes, replace `.editorconfig:21` with `resharper_inconsistent_naming_highlighting = suggestion`, then check the effective naming settings in Rider: EditorConfig, solution-personal auto-detection, Unity serialized-field rules and migrated `UserRules` can interact with or override the candidate. The predefined keys may be migrated by the installed version; if necessary, configure the same categories in Rider and **Save To Solution team-shared**, then inspect the generated `.sln.DotSettings` rather than guessing migration internals. Do not mix competing imported `dotnet_naming_rule.*` blocks with these settings without checking precedence. JetBrains also requires reading EditorConfig/project settings to be enabled for Rider naming inspections.

Verify using disposable, non-production samples containing both correct and wrong names: private/public and readonly instance fields (`speed` vs `_speed`/`Speed`); private/public constants and local constants (`MaxCount` vs `maxCount`); private/public static readonly (`DefaultColor` vs `defaultColor`); mutable static fields (`cache` vs `_cache`/`Cache`); and Unity-serialized instance fields. Confirm correct names are accepted and wrong names flagged in both Rider and `jb inspectcode` at suggestion severity, using the same solution and team-shared layer. Check the actual SARIF locations and effective rules, not just totals; only then update the baseline. This review did not execute those checks, so it cannot claim the rules work in Rider 2026.3.2 or explain why previous attempts failed.

## Up to five other pre-submission priorities

1. When authorized, verify a silent browser build with focus changes, pause/resume, title/result layout and result-card/QR positioning (`Assets/Scripts/GameShow.cs:84-108`, `Assets/Scripts/Hud.cs:240-338,821-959`). Do not treat editor-only testing as a build check.
2. Add targeted boundary tests for expiry-frame delivery, start/retry/demo transitions and ball collision/cooldown; existing coverage includes demo and packet loss (`Assets/Tests/PlayMode/GrayBoxPlayTests.cs:478-508,526-561`) and basic kicking (`Assets/Tests/PlayMode/GrayBoxPlayTests.cs:599-615`).
3. Improve inspection-baseline review: `Tools/inspect.py:30-37,51-60` compares counts per rule only, so one new finding can replace a fixed finding of the same kind without increasing the count. Compare stable locations/fingerprints or review SARIF deltas as well; confirm the palette identities and external check-script callers before presenting them as verified.

## Not checked

No Unity, game, sound, build, tests, `jb`, formatter, commit or publishing operation was run. No browser, real device, persistent-settings restart, inspection output, or effective Rider/CLI naming configuration was checked. The DotSettings candidate and all recommended fixes remain unimplemented and unverified; only this report was written.