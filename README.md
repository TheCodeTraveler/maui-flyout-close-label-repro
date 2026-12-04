# maui-flyout-close-label-repro

On Android, a .NET MAUI Shell flyout's navigation button (the hamburger) gets the accessibility label `OK` while the flyout is open, instead of a "close" label. The label comes from `android.R.string.ok`, which `ShellToolbarTracker` passes as the `ActionBarDrawerToggle` close description.

CI: [run 47392294677](https://github.com/TheCodeTraveler/maui-flyout-close-label-repro/actions/runs/47392294677)
Upstream issue: [dotnet/maui#41304](https://github.com/dotnet/maui/issues/41304)

## Repro

Needs:
- the .NET 11 SDK (`global.json`) and the `maui-android` workload
- a running x86_64 Android emulator (for an arm64 emulator or a device, add `-p:RuntimeIdentifier=android-arm64` to the build, after cleaning `bin/`)
- `adb` on `PATH`, and GNU `timeout` (macOS: `brew install coreutils`)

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

## Cases

One minimal Shell app (`Flyout` behavior, two items). `FlyoutLabelProbe` finds the Shell toolbar and `DrawerLayout` at startup, optionally opens the flyout, and logs one `FLYOUT_RESULT` JSON line with the toolbar's `NavigationContentDescription`. `ci/run-legs.sh` starts the app once per case with `--es mode <case>`; `ci/assert-results.py` checks each marker.

| Case | What it does | Passes when |
|---|---|---|
| `bug` | Opens the flyout | the flyout is open and the description is `OK` |
| `control` | Leaves the flyout closed | the description is `Open navigation drawer` |
| `fix` | Opens the flyout after adding a `DrawerLayout` listener. `DrawerLayout` notifies Shell's toggle after this listener, so the listener posts `Close navigation drawer` to run after the toggle sets `OK` | the flyout is open and the description is `Close navigation drawer` |

A missing marker, an app error or a flyout that did not open fails the case, so nothing passes without running. The workflow is green only when the bug is shown and the control and fix cases are clean. The job summary lists expected against observed per case. The `uiautomator` column in it is informational: it lists the toolbar `ImageButton` labels from `uiautomator dump`, the tree UI automation tools read.

The `fix` case is a workaround from user code, not a fix of the cause. Apps cannot change the string Shell passes to the toggle.

TalkBack is not tested. On open, `DrawerLayout` calls its listeners (the toggle sets `OK`) and then marks the content view, which holds the toolbar, as not important for accessibility, so TalkBack doesn't hear `OK`. UI automation that also reads views not important for accessibility, such as `uiautomator dump` (the uiautomator column of the job summary), sees it.

## Root cause and recommended fix

`src/Controls/src/Core/Compatibility/Handlers/Shell/Android/ShellToolbarTracker.cs` builds the toggle (permalinks: [line 433](https://github.com/dotnet/maui/blob/5e4acac29f253a7e969c2bf0f6479eb110783be2/src/Controls/src/Core/Compatibility/Handlers/Shell/Android/ShellToolbarTracker.cs#L433) for the close label, [line 604](https://github.com/dotnet/maui/blob/5e4acac29f253a7e969c2bf0f6479eb110783be2/src/Controls/src/Core/Compatibility/Handlers/Shell/Android/ShellToolbarTracker.cs#L604) for the toggle listener, at tag `11.0.10`) with `Resource.String.nav_app_bar_open_drawer_description` for the open label and `R.String.Ok` (`android.R.string.ok`) for the close label. The line comes from Xamarin.Forms and has not changed since MAUI's first version of the file. MAUI 11's new `ShellHandler` still creates this tracker, so 11.0.10 and `main` are affected. AndroidX Navigation UI, which supplies the open label, has no close-drawer string.

Recommended fix: add a localized string resource such as `Close navigation drawer` to MAUI's Android resources and pass it as `closeDrawerContentDescRes`.

## License

MIT, see `LICENSE`.
