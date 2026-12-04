# maui-flyout-close-label-repro

On Android, a .NET MAUI Shell flyout's navigation button (the hamburger) gets the accessibility label `OK` while the flyout is open, instead of a "close" label. The label comes from `android.R.string.ok`, which `ShellToolbarTracker` passes as the `ActionBarDrawerToggle` close description.

CI: (run link added after the first run)
Upstream issue: (to be filed)

## Repro

Needs the .NET 11 SDK (`global.json`) and the `maui-android` workload, plus an x86_64 Android emulator (the project pins `RuntimeIdentifier` `android-x64`; for an arm64 emulator or device add `-p:RuntimeIdentifier=android-arm64` to the build) and GNU `timeout` (macOS: `brew install coreutils`).

```bash
# with an emulator running; run-legs.sh writes artifacts/legs/<leg>/
dotnet build src/FlyoutLabelRepro -c Debug && bash ci/run-legs.sh && python3 -I ci/assert-results.py artifacts
```

## Observed vs expected

| State | Observed | Expected |
|---|---|---|
| Flyout closed | `Open navigation drawer` | `Open navigation drawer` |
| Flyout open | `OK` | a close label, such as `Close navigation drawer` |

## Versions

- .NET SDK 11.0.100, `Microsoft.Maui.Controls` 11.0.10, `net11.0-android`, minimum Android 24
- Android emulator API 36 (`google_apis`, x86_64) on GitHub's `ubuntu-24.04`

## Legs

One minimal Shell app (`Flyout` behavior, two items). `FlyoutLabelProbe` finds the Shell toolbar and `DrawerLayout` at startup, optionally opens the flyout, and logs one `FLYOUT_RESULT` JSON line with the toolbar's `NavigationContentDescription`. `ci/run-legs.sh` starts the app once per leg with `--es mode <leg>`; `ci/assert-results.py` checks each marker.

| Leg | What it does | Passes when |
|---|---|---|
| `bug` | Opens the flyout | the flyout is open and the description is `OK` |
| `control` | Leaves the flyout closed | the description is `Open navigation drawer` |
| `fix` | Opens the flyout after adding a `DrawerLayout` listener that posts `Close navigation drawer` to the toolbar once the drawer opens (Shell's own listener runs after it and sets `OK` first, so the post defers the label) | the flyout is open and the description is `Close navigation drawer` |

A missing marker, an app error or a flyout that did not open fails the leg, so nothing passes without running. The workflow is green only when the bug is shown and the control and fix legs are clean. The job summary lists expected against observed per leg. The `uiautomator` column in it is informational: it lists the toolbar `ImageButton` labels from `uiautomator dump`, the tree UI automation tools read.

The `fix` leg is a workaround from user code, not a fix of the cause. Apps cannot change the string Shell passes to the toggle.

TalkBack is not tested. `DrawerLayout` marks the content view (which holds the toolbar) as not important for accessibility while a drawer is open, so TalkBack may rarely or never speak the label. UI automation that also reads views not important for accessibility, such as `uiautomator dump` (the uiautomator column of the job summary), sees it.

## Root cause and recommended fix

`src/Controls/src/Core/Compatibility/Handlers/Shell/Android/ShellToolbarTracker.cs` builds the toggle with `Resource.String.nav_app_bar_open_drawer_description` for the open label and `R.String.Ok` (`android.R.string.ok`) for the close label. The line comes from Xamarin.Forms and has not changed since MAUI's first version of the file. MAUI 11's new `ShellHandler` still creates this tracker, so 11.0.10 and `main` are affected. AndroidX has no close-drawer string.

Recommended fix: add a localized string resource such as `Close navigation drawer` to MAUI's Android resources and pass it as `closeDrawerContentDescRes`.

## License

MIT, see `LICENSE`.
