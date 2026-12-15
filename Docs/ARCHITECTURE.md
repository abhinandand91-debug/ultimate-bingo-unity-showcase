# Bingo: how the code is organised

A timed 75-ball Bingo game. Balls are called, the player taps matching numbers on a 5x5 card for points, and each
level has a goal (lines, corners, X, blackout or a score). This guide is for someone new to the project.

## 1. The big idea: layers that only look downwards

```
Bootstrap  ->  UI  ->  App  ->  Core
                       ^
              Infrastructure
```

| Layer (folder under `Assets/_Project/Scripts`) | What lives there | May use Unity? |
|---|---|---|
| **Core** | The game rules: card, balls, scoring, patterns, power-up effects, the session. | **No** (pure C#) |
| **App** | The game flow: states, presenters, config, view *interfaces*. Decides *what happens*. | A little (ScriptableObjects) |
| **Infrastructure** | Real services: saving to PlayerPrefs, audio playback, scene loading. | Yes |
| **UI** | Everything you can see: MonoBehaviour views, animations, particle effects, dialogs. | Yes |
| **Bootstrap** | The two entry points that create and connect everything. | Yes |
| **Editor** | A tool that builds the prefabs and scenes from code. | Editor only |

The rule that makes the code easy to change: **a layer never knows about the layers above it.** Core has no idea a
screen exists; App talks to screens only through interfaces (`IBoardView`, `IHudView`, ...). That is why the whole
game can run (and be tested) with no UI at all.

## 2. How a tap becomes a score

1. The player taps a cell. `CellView` (UI) reports the tap to `BoardView`, which raises `CellClicked`.
2. `BoardPresenter` (App) hears it and calls `session.TryMark(index)`.
3. `BingoSession` (Core) checks the rules: was that number called? A shield? A streak? It updates the score and
   **publishes events** such as `CellMarked`, `ScoreChanged`, `PatternCompleted`.
4. Presenters (App) are subscribed to those events. `HudPresenter` updates the score text, `AudioPresenter` plays a
   sound, `EffectsPresenter` plays particles, and so on, each through a view interface.

So: **Core decides, events announce, presenters translate, views draw.** Nothing in Core touches the screen.

## 3. The flow of the app

Scenes: `Boot` then `Gameplay`.

* **Boot** (`AppBootstrapper`) creates the long-lived services (saving, audio, dialogs, inventory, loadout), shows a
  loading bar, preloads `Gameplay`, then switches to it.
* **Gameplay** (`GameplayInstaller`) builds the scene's own objects and runs a small state machine:

```
Menu -> LevelSelect -> Loadout -> Play -> Result
  ^         ^                      |        |
  |         +----------------------+--------+  (Retry / Next level skip the loadout screen)
  +--------- quit / menu ---------------------
```

Each step is a class in `App/Flow` (`MenuState`, `LevelSelectState`, `LoadoutState`, `PlayState`, `ResultState`).
A state asks the `GameStateMachine` to switch; it never creates the next state itself.

## 3b. The tutorial (first-time experience)

A brand-new player who presses PLAY gets a guided round before the levels (`TutorialState`). It is a **real round on the
real rules**: only the card and the ball order are scripted (`App/Ftue/FtueScenario.cs`).

| Piece | Job |
|---|---|
| `FtueScript` | The lessons, as a plain list of `FtueStep`s (text, what to spotlight, what must happen to move on). **Edit this to change the tutorial.** |
| `FtueDirector` | Shows one step at a time, watches the real game events to see when the player did what was asked, and is the **input gate**. |
| `IInputGate` | "May this tap happen right now?" Normal play allows everything; the tutorial allows only the taught tap. |
| `IFtueView` / `FtueView` | The overlay: dims everything except a spotlight, points with a hand, shows the message bubble, Continue and Skip. |
| `IFtueProgress` | Remembers the tutorial as seen (versioned). Skipping counts as seen. The menu's lightbulb button replays it. |

While the player reads or has to act the round is paused (`FtueDirector.GameIsPaused`), so a ball never runs out on
them. The tutorial uses its own throw-away power-up charges, so nothing the player owns is spent.

## 4. Where things are

| I want to... | Look in |
|---|---|
| change scoring numbers, timings, power-up tuning | the `GameConfig` asset (`Assets/_Project/Data`) |
| change a level (goal, time, speed, stars, reward) | the `LevelCatalog` asset |
| understand the rules | `Core/Session/BingoSession*.cs`, `Core/Levels/LevelObjective.cs` |
| see every event the game publishes | `Core/Events/GameEvents.cs` |
| see what a screen can do | `App/Views/I*View.cs` (the contracts) |
| change what happens when something occurs | `App/Presenters/*` and `App/Flow/*` |
| change how something looks | `UI/*` (and `Editor/BingoProjectBuilder*.cs` for layout) |
| change the tutorial lessons | `App/Ftue/FtueScript.cs` (card and ball order: `FtueScenario.cs`) |
| change particle effects | `UI/EffectsView.cs`, `UI/Fx/*`, and the `FxLibrary` asset |
| change saving | `Infrastructure/PlayerPrefs*.cs` |

## 5. Recipes

**Add a power-up**
1. Add a value to `PowerUpId` (`Core/PowerUps/PowerUpId.cs`).
2. Write its effect in `PowerUpEffects.cs` (`CanActivate`, `Activate`, `ActiveFraction`) and register it in
   `PowerUpCatalog.CreateDefault()`. If it needs a new session ability, add a method in `BingoSession.PowerUps.cs`.
3. Add default tuning in `PowerUpSettings.Defaults()`, a name/description in `App/PowerUpNames.cs`, and an icon entry
   in `ConfigurePowerUpSkins` (`Editor/BingoProjectBuilder.Assets.cs`). Rebuild with the Bingo menu.

**Add a level goal**: add an `ObjectiveKind`, handle it in `ObjectiveEvaluator.Progress` (and `NearCompleteCells`),
and give it text in `App/Levels/ObjectiveText.cs`.

**Add a screen**: define an interface in `App/Views`, a null version in `App/NullObjects.cs`, a MonoBehaviour in `UI`,
build it in `BingoProjectBuilder.Screens.cs`, and drive it from a state in `App/Flow`.

**Add an effect**: add an `FxId`, map a prefab to it in `CreateFxLibrary` (`BingoProjectBuilder.Assets.cs`), and play
it from `EffectsView`. Rule of thumb: an effect must never cover something the player needs to read.

## 6. Handy rules used everywhere

* **Null objects**: every view/service has a do-nothing version (`App/NullObjects.cs`). A missing piece of UI is
  replaced by one instead of throwing, so the game flow never depends on the UI.
* **Events, not references**: parts talk through the typed `EventBus`; remember to dispose subscriptions
  (`PresenterBase` does it for you).
* **Saves are small and versioned**: inventory and loadout are one text value each; an unknown newer version is read
  but never overwritten; rewards carry a grant id so they can never be paid twice.
* **One class per file**, named like the class. Tiny catalogues that belong together (`GameEvents.cs`,
  `NullObjects.cs`, `PowerUpEffects.cs`) are the exception.

## 7. Tests

* `Tests/EditMode`: fast tests of rules and flow with no scene (about 170). Folders: `Core`, `Levels`, `PowerUps`,
  `Flow`, `Audio`, plus `Support` (shared helpers like `Cards.Deterministic()`).
* `Tests/PlayMode`: boots the real scenes and plays them. A few tests only run when the environment variable
  `BINGO_SHOT_DIR` is set; they save screenshots/measurements into that folder.

Run them from `Window > General > Test Runner`, or in batch mode:

```
Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml
```

(The editor must be closed for batch mode.)

## 8. Tools (`Tools/`)

* `PrepareUiKit.py` prepares the exported UI art (crops, 9-slice borders).
* `ExtractUnityPackage.py` pulls a chosen subset out of a `.unitypackage` together with what it references.
* `GenerateSfx.py` generates the placeholder sound effects.

## 9. Third-party code

`Assets/_Project/ThirdParty`: the AfterHours UIKit (dialogs/alerts, needs DOTween in `Assets/Plugins`). The Epic Toon FX
prefabs used in the private project are not part of this public copy.

## Analytics

- `IAnalyticsService.Track(AnalyticsEvent)`; event names live in `AnalyticsEvents`. Everything takes the service optionally and falls back to `NullAnalyticsService`.
- `AnalyticsService` only records when `IAnalyticsConsent` is `Granted`; it adds session id, sequence number, time and common params (platform, version), batches 20 events and hands JSON lines to sinks (`JsonLinesFileAnalyticsSink` -> `persistentDataPath/analytics.jsonl`, `DebugLogAnalyticsSink` in the editor).
- `AppLifecycle` flushes every 30 s, on pause and on quit. `MenuState` asks for consent once ("HELP IMPROVE BINGO?").
- To send events to a real backend, add one more `IAnalyticsSink`; nothing else changes.

## Shop and in-app purchases

- `ShopCatalog` (ScriptableObject, `GameConfig.shop`) lists products: store id, contents (power-up charges), one-time flag, badge, fallback price.
- `IPurchaseService` is the store: `FakePurchaseService` (editor / development builds), `UnavailablePurchaseService`, and `UnityIapPurchaseService` (assembly `Bingo.Infrastructure.Iap`, only compiled while `com.unity.purchasing` is installed; registers through `PurchaseServiceRegistry`).
- `PurchaseProcessor` turns a completed purchase into inventory charges, once per transaction id (`PowerUpInventory.Grant` with a grant id); one-time products are remembered in `IPurchaseLedger`. The real store adapter grants first and confirms the order afterwards.
- `ShopState` / `ShopView` / `ShopTileView` are the screen. Store ids in the builder (`com.defaultcompany.bingo.*`) are placeholders.

## Title balls

`TitleBallsView` makes the five B-I-N-G-O balls on the menu hop in a wave (pure decoration; built by `BuildMenuScreen`).
