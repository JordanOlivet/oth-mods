# /// script
# requires-python = ">=3.11"
# dependencies = []
# ///
"""Compare mod settings on the game's own flybys: the graphics card's power, the frame rate and the slowest frames.

    uv run tools/bench.py --variant without=off:OTHPerfFix.dll --variant tuned= --rounds 4

Each variant is a name and its changes to the installed mods, comma separated: `off:<DLL>` turns a mod off,
`<Section>.<Key>=<value>` sets a line of UserData/MelonPreferences.cfg (the MelonLoader mods only), `game:<Option>=<level>` applies a level of one
of the game's graphics options for the run (`game:VolumetricLight=2`). A round plays every flyby once with every
variant, one start of the game each (about a minute); the order turns from one round to the next, so a drift of the
machine does not fall on one variant. Nothing else may load the graphics card meanwhile.

The runs are kept in the --out folder, one line each in runs.jsonl with the frame times beside it; `--report <folder>`
prints its table again. The mods as they were before are kept in %LOCALAPPDATA%/oth-mods/bench-mods/ until they are
put back: after a bench that was cut, `--restore` puts them back. Exit code 0 when every run was measured, 1 when one was not, 2 on a wrong request.
"""
from __future__ import annotations

import argparse
import datetime
import json
import re
import shutil
import statistics
import subprocess
import sys
import tempfile
import time
from pathlib import Path

import game

PREFERENCES = "UserData/MelonPreferences.cfg"
# The preferences and the names of the DLLs from before a run, on the disk: a bench killed in the middle loses its memory.
KEPT_MODS = game.TOOL_DATA / "bench-mods"
# The game's two flybys of its first valley, numbered from 1 as its -benchmarkIndex, and the seconds both spend on
# their path: the first lasts about 21 s, the second about 19 s (2026-12-28).
FLYBY_SECONDS = {1: 20, 2: 18}
SETTLED_IDLE_PERCENT = 15
LOWS = {"low1": 0.01, "low01": 0.001, "low001": 0.0001}


def slowest_rate(milliseconds: list[float], share: float) -> float:
    """The frame rate of the slowest frames, that share of them and at least one: the mean of their times, inverted."""
    count = max(1, round(len(milliseconds) * share))
    return 1000 / statistics.fmean(sorted(milliseconds)[-count:])


def average_rate(milliseconds: list[float]) -> float:
    return 1000 / statistics.fmean(milliseconds)


def set_preference(text: str, section: str, key: str, value: str) -> str:
    """The preferences with that line changed. A key absent or present twice in its section is an error: a change that
    does nothing would read as a setting that costs nothing."""
    parts = re.split(r"(?m)^(?=\[)", text)
    owners = [index for index, part in enumerate(parts) if part.startswith(f"[{section}]")]
    pattern = re.compile(rf"(?m)^{re.escape(key)}[ \t]*=.*?(?=\r?$)")
    found = sum(len(pattern.findall(parts[index])) for index in owners)
    if found != 1:
        raise ValueError(f"{section}.{key} is {found} times in the preferences, not once")
    for index in owners:
        parts[index] = pattern.sub(lambda _: f"{key} = {value}", parts[index])
    return "".join(parts)


def parse_variant(text: str) -> tuple[str, list[tuple[str, ...]]]:
    """A variant's name and its changes, each ("off", dll), ("game", option, level) or
    ("set", section, key, value)."""
    name, equals, rest = text.partition("=")
    if not equals or not re.fullmatch(r"[A-Za-z0-9-]+", name):
        raise ValueError(f"a variant is <name>=<changes>, the name in letters, digits and '-': {text}")
    changes: list[tuple[str, ...]] = []
    for change in filter(None, rest.split(",")):
        if change.startswith("off:"):
            changes.append(("off", change.removeprefix("off:")))
        elif match := re.fullmatch(r"game:(\w+)=(\d+)", change):
            changes.append(("game", *match.groups()))
        elif match := re.fullmatch(r"(\w+)\.(\w+)=(.+)", change):
            changes.append(("set", *match.groups()))
        else:
            raise ValueError(f"a change is off:<dll>, game:<Option>=<level> or <Section>.<Key>=<value>: {change}")
    return name, changes


def power_between(log: str, started_at: float, ended_at: float) -> list[tuple[float, float]]:
    """The (watts, load percent) nvidia-smi logged between the two times."""
    readings = []
    for line in log.splitlines():
        fields = [field.strip() for field in line.split(",")]
        try:
            moment = datetime.datetime.strptime(fields[0], "%Y/%m/%d %H:%M:%S.%f").timestamp()
            reading = float(fields[1]), float(fields[2])
        except (ValueError, IndexError):
            continue  # The log's last line, cut when the reader was stopped.
        if started_at <= moment <= ended_at:
            readings.append(reading)
    return readings


def rounds_of(variants: list[str], rounds: int) -> list[list[str]]:
    """Each round's order: every variant takes each place in turn."""
    return [variants[turn % len(variants):] + variants[:turn % len(variants)] for turn in range(rounds)]


def report(runs: list[dict], times_of) -> str:
    """One line per flyby and variant. The lows are read on the frames of all its runs together: a run alone has too
    few for the slowest 0.01 %."""
    lines = ["| Flyby | Variant | Runs | Frames | W mean (each run) | GPU load | Average | 1% low | 0.1% low | 0.01% low |",
             "|---|---|---|---|---|---|---|---|---|---|"]
    for key in dict.fromkeys((run["flyby"], run["variant"]) for run in sorted(runs, key=lambda run: run["flyby"])):
        group = [run for run in runs if (run["flyby"], run["variant"]) == key]
        pooled = [value for run in group for value in times_of(run)]
        lows = " | ".join(f"{slowest_rate(pooled, share):.1f}" for share in LOWS.values())
        watts = [run["watts"] for run in group]
        lines.append(
            f"| {key[0]} | {key[1]} | {len(group)} | {len(pooled)} | {statistics.fmean(watts):.1f}"
            f" ({', '.join(f'{value:.0f}' for value in watts)}) | {statistics.fmean(run['load'] for run in group):.0f} %"
            f" | {average_rate(pooled):.1f} | {lows} |")
    return "\n".join(lines)


def gpu_reader(target) -> subprocess.Popen:
    return subprocess.Popen(
        ["nvidia-smi", "--query-gpu=timestamp,power.draw.instant,utilization.gpu", "--format=csv,noheader,nounits",
         "-lms", "100"], stdout=target)


def card_is_free() -> bool:
    readings = subprocess.run(
        ["nvidia-smi", "--query-gpu=utilization.gpu", "--format=csv,noheader,nounits"],
        capture_output=True, text=True, check=True).stdout.split()
    return int(readings[0]) <= SETTLED_IDLE_PERCENT


def installed_mod(name: str) -> Path:
    path = next((path for path in game.mod_files() if path.name == name), None)
    if path is None:
        raise ValueError(f"no mod {name} is on: a variant without it would measure the same thing twice")
    return path


def check(changes: list[tuple[str, ...]]) -> None:
    """Raises ValueError for a change that could not be applied, before any run."""
    for kind, *rest in changes:
        if kind == "off":
            installed_mod(rest[0])
        elif kind == "set":
            set_preference((game.game_folder() / PREFERENCES).read_bytes().decode("utf-8"), *rest)


def keep_mods() -> None:
    writing = KEPT_MODS.with_name(KEPT_MODS.name + ".part")
    shutil.rmtree(writing, ignore_errors=True)
    writing.mkdir(parents=True)
    shutil.copyfile(game.game_folder() / PREFERENCES, writing / "preferences.cfg")
    (writing / "names.json").write_text(json.dumps([str(path) for path in sorted(game.mod_files())]), encoding="utf-8")
    # Under its final name once complete only.
    writing.rename(KEPT_MODS)


def put_mods_back() -> bool:
    """False, and the kept copy stays, when the mods are not as they were."""
    if game.running():
        print("bench: the game still runs: close it, then run tools/bench.py --restore")
        return False
    names = {Path(text) for text in json.loads((KEPT_MODS / "names.json").read_text(encoding="utf-8"))}
    try:
        shutil.copyfile(KEPT_MODS / "preferences.cfg", game.game_folder() / PREFERENCES)
    finally:
        named = game.restore_mod_names(names)
    if named:
        shutil.rmtree(KEPT_MODS)
    return named


def apply(changes: list[tuple[str, ...]]) -> None:
    for kind, *rest in changes:
        if kind == "off":
            path = installed_mod(rest[0])
            path.rename(game.other_name(path))
        elif kind == "set":
            path = game.game_folder() / PREFERENCES
            text = path.read_bytes().decode("utf-8")
            path.write_bytes(set_preference(text, *rest).encode("utf-8"))


def measure(variant: str, changes: list[tuple[str, ...]], flyby: int, number: int, out: Path) -> dict | None:
    """One start of the game; None when it could not be measured. The mods are left as they were found."""
    name = f"{number:02}-{variant}-{flyby}"
    commands = out / f"{name}.cmd"
    options = "".join(f"graphics {change[1]} {change[2]}\n" for change in changes if change[0] == "game")
    commands.write_text(f"wait until 120 benchmarkRunning true\n{options}frames {name} {FLYBY_SECONDS[flyby]}\n", encoding="utf-8")
    outbox = game.mailbox() / "outbox.jsonl"
    start = outbox.stat().st_size if outbox.exists() else 0
    with tempfile.TemporaryFile("w+", encoding="utf-8") as power_log:
        reader = gpu_reader(power_log)
        keep_mods()
        try:
            apply(changes)
            code = game.run([commands], 200, f"-benchmark -benchmarkIndex {flyby} -benchmarkTime 13:00 -benchmarkNoQuit")
        finally:
            reader.terminate()
            reader.wait()
            back = put_mods_back()
        power_log.seek(0)
        power = power_log.read()
    with outbox.open("rb") as stream:
        stream.seek(start)
        replies = [json.loads(line) for line in stream.read().splitlines()]
    recorded = next((reply for reply in replies if reply["cmd"].startswith("frames ") and reply["ok"]), None)
    if code != 0 or recorded is None or not back:
        return None
    readings = power_between(power, recorded["startedAt"], recorded["endedAt"])
    if not readings:
        print("bench: nvidia-smi gave no reading during the flyby")
        return None
    times = f"{name}.frames.txt"
    shutil.move(recorded["path"], out / times)
    return {"variant": variant, "flyby": flyby, "times": times, "frames": recorded["frames"],
            "watts": round(statistics.fmean(watts for watts, _ in readings), 1),
            "load": round(statistics.fmean(load for _, load in readings), 1)}


def read_times(folder: Path, run: dict) -> list[float]:
    return [float(line) for line in (folder / run["times"]).read_text(encoding="utf-8").split()]


def print_report(folder: Path) -> None:
    runs = [json.loads(line) for line in (folder / "runs.jsonl").read_text(encoding="utf-8").splitlines()]
    print(report(runs, lambda run: read_times(folder, run)))


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8", line_buffering=True)
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--variant", action="append", default=[], help="<name>=<changes>; may be repeated")
    parser.add_argument("--rounds", type=int, default=3)
    parser.add_argument("--out", type=Path, help="a new folder for the runs")
    parser.add_argument("--report", type=Path, help="print the table of that folder's runs, and measure nothing")
    parser.add_argument("--restore", action="store_true", help="put the mods back after a bench that was cut")
    arguments = parser.parse_args()
    if arguments.restore:
        if not KEPT_MODS.exists():
            print("bench: no bench was cut: nothing to put back")
            return 0
        return game.alone(lambda: 0 if put_mods_back() else 1)
    if arguments.report:
        print_report(arguments.report)
        return 0
    try:
        variants = dict(parse_variant(text) for text in arguments.variant)
    except ValueError as error:
        parser.error(str(error))
    if not variants or not arguments.out:
        parser.error("give at least one --variant, and --out")
    if len(variants) < len(arguments.variant):
        parser.error("two variants have the same name")
    return game.alone(lambda: play_rounds(variants, arguments.rounds, arguments.out))


def play_rounds(variants: dict[str, list[tuple[str, ...]]], rounds: int, out: Path) -> int:
    if game.running() or game.save_backups().left_by_cut_run():
        print("bench: the game is running, or an earlier run was cut: see tools/game.py")
        return 2
    if KEPT_MODS.exists():
        print(f"bench: an earlier bench was cut: --restore puts its mods back; to keep them as they are, delete {KEPT_MODS}")
        return 2
    try:
        for changes in variants.values():
            check(changes)
    except ValueError as error:
        print(f"bench: {error}")
        return 2
    out.mkdir(parents=True)
    number = failures = 0
    for order in rounds_of(list(variants), rounds):
        for flyby in FLYBY_SECONDS:
            for variant in order:
                number += 1
                if not game.wait_for(card_is_free, 60):
                    print("bench: the graphics card is busy with something else: stopped")
                    return 1
                print(f"bench: run {number} of {len(variants) * len(FLYBY_SECONDS) * rounds}: {variant},"
                      f" flyby {flyby}, {time.strftime('%H:%M:%S')}")
                result = measure(variant, variants[variant], flyby, number, out)
                if result is None:
                    failures += 1
                    print(f"bench: run {number} was not measured")
                    if game.running() or KEPT_MODS.exists() or game.save_backups().left_by_cut_run():
                        return 1
                    continue
                print(f"bench: result {json.dumps(result)}")
                with (out / "runs.jsonl").open("a", encoding="utf-8") as stream:
                    stream.write(json.dumps(result) + "\n")
    if failures < number:
        print_report(out)
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
