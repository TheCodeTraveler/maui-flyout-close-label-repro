"""Compares each leg's marker line with its expectation and writes a job summary. Exit 1 unless every leg is as expected."""
import json
from collections import namedtuple
import os
import re
import sys
import xml.etree.ElementTree as ET

OPEN_LABEL = "Open navigation drawer"
CLOSE_LABEL = "Close navigation drawer"

Leg = namedtuple("Leg", "name what expected_open expected_description")

LEGS = [
    Leg("bug", "Flyout open, Shell's own toggle", True, "OK"),
    Leg("control", "Flyout closed", False, OPEN_LABEL),
    Leg("fix", "Flyout open, listener sets the label", True, CLOSE_LABEL),
]


def read_marker(folder):
    path = os.path.join(folder, "repro.txt")
    if not os.path.exists(path):
        return None, "no repro.txt (the leg did not run)"
    text = open(path, encoding="utf-8", errors="replace").read()
    errors = re.findall(r"FLYOUT_ERROR (.*)", text)
    if errors:
        return None, "app error: " + errors[0][:200]
    match = re.search(r"FLYOUT_RESULT (\{.*\})", text)
    if not match:
        return None, "marker line FLYOUT_RESULT missing"
    return json.loads(match.group(1)), None


def uiautomator_labels(folder):
    path = os.path.join(folder, "ui.xml")
    try:
        root = ET.parse(path).getroot()
    except (OSError, ET.ParseError):
        return "(no dump)"
    labels = [n.get("content-desc") for n in root.iter("node") if n.get("class", "").endswith("ImageButton") and n.get("content-desc")]
    return ", ".join(f'"{label}"' for label in labels) or "(none)"


def main(results_folder):
    rows, failures = [], 0
    for name, what, expected_open, expected_description in LEGS:
        folder = os.path.join(results_folder, "legs", name)
        marker, problem = read_marker(folder)
        if marker is None:
            observed, status = problem, "FAIL"
        else:
            good = marker.get("mode") == name and marker.get("drawerOpen") is expected_open and marker.get("description") == expected_description
            observed = f'drawerOpen={marker.get("drawerOpen")}, description="{marker.get("description")}" (API {marker.get("apiLevel")})'
            status = "PASS" if good else "FAIL"
        failures += status == "FAIL"
        expected = f'drawerOpen={expected_open}, description="{expected_description}"'
        rows.append(f"| {name} | {what} | {expected} | {observed} | {uiautomator_labels(folder)} | {status} |")

    verdict = "All legs as expected: the bug is shown and the control and fix legs are clean." if not failures else f"{failures} leg(s) not as expected."
    summary = "\n".join([
        "## Shell flyout close label",
        "",
        "The bug leg passes only when the toolbar's navigation description is `OK` with the flyout open. Control and fix legs pass only when clean.",
        "",
        "| Leg | Setup | Expected | Observed | ImageButton labels in uiautomator dump (info) | Result |",
        "|---|---|---|---|---|---|",
        *rows,
        "",
        verdict,
    ])
    print(summary)
    target = os.environ.get("GITHUB_STEP_SUMMARY")
    if target:
        with open(target, "a", encoding="utf-8") as handle:
            handle.write(summary + "\n")
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1] if len(sys.argv) > 1 else "artifacts"))
