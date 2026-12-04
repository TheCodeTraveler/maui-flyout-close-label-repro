#!/usr/bin/env bash
# Runs on the booted emulator. A failing leg must not stop the others, so there is no `set -e`.
set -u -o pipefail

package=com.example.flyoutlabelrepro
# After an arm64 build both apks exist, so the x64 one is picked explicitly
apk=$(find src/FlyoutLabelRepro/bin -name '*-Signed.apk' -path '*android-x64*' | head -1)
[ -n "$apk" ] || apk=$(find src/FlyoutLabelRepro/bin -name '*-Signed.apk' | head -1)
[ -n "$apk" ] || { echo "No signed apk found under src/FlyoutLabelRepro/bin."; exit 1; }
mkdir -p artifacts/legs

adb logcat -G 16M

timeout 300 adb install -r "$apk" > artifacts/install.txt 2>&1 || { sleep 10; timeout 300 adb install -r "$apk" > artifacts/install.txt 2>&1; } || { cat artifacts/install.txt; exit 1; }

for mode in bug control fix; do
    folder="artifacts/legs/$mode"
    mkdir -p "$folder"
    adb shell am force-stop "$package"
    adb logcat -c
    timeout 60 adb shell am start -W -n "$package/$package.MainActivity" --es mode "$mode" > "$folder/am-start.txt" 2>&1

    waited=0
    while [ "$waited" -lt 120 ]; do
        adb logcat -d -s FlyoutLabelRepro:I > "$folder/poll.txt" 2>&1
        grep -q -E 'FLYOUT_RESULT|FLYOUT_ERROR' "$folder/poll.txt" && break
        sleep 2
        waited=$((waited + 2))
    done
    echo "leg $mode waited ${waited}s"

    # The tree UI automation tools read, as a cross-check of the toolbar property the app reports
    timeout 60 adb shell uiautomator dump "/sdcard/ui-$mode.xml" > "$folder/uiautomator.txt" 2>&1
    adb pull "/sdcard/ui-$mode.xml" "$folder/ui.xml" >> "$folder/uiautomator.txt" 2>&1

    adb logcat -d > "$folder/logcat.txt"
    adb logcat -d -s FlyoutLabelRepro:I > "$folder/repro.txt"
    adb shell am force-stop "$package"
done
exit 0
