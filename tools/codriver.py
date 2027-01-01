# /// script
# requires-python = ">=3.11"
# dependencies = []
# ///
"""Send commands to the test mod OTH.CoDriver in the running game and print its replies (ADR-011).

    uv run tools/codriver.py tests/e2e/e3-codriver-base.cmd  # the commands of a file
    uv run tools/codriver.py -c state -c "ui Canvas"          # commands given here
    uv run tools/codriver.py --timeout 300 <file>             # a longer run (120 s by default)

The game folder is OTH_GAME_FOLDER, or the Steam path. Each reply is printed as its JSON line. A failed command
ends its file: the commands after it answer `skipped` (ADR-016). Exit code 0 when every command answered ok,
1 when one failed or the run timed out, 2 when the game never took the file or its process ended.
"""
from __future__ import annotations

import argparse
import json
import os
import sys
import time
from collections.abc import Callable
from pathlib import Path

STEAM_GAME = Path(r"C:\Program Files (x86)\Steam\steamapps\common\over the hill")
POLL_SECONDS = 0.2
# The mod reads its inbox four times a second: a file still there after this long was never taken.
TAKE_DEADLINE_SECONDS = 10


def commands_of(lines: list[str]) -> int:
    return sum(1 for line in lines if line.strip() and not line.strip().startswith("#"))


def send(folder: Path, name: str, lines: list[str]) -> Path:
    inbox = folder / "inbox"
    if not inbox.is_dir():
        raise SystemExit(f"codriver: no inbox at {inbox}: is OTH.CoDriver installed, and the game started once?")
    # Written under another name, then renamed, so the mod never reads half a file.
    partial = inbox / f"{name}.part"
    partial.write_text("\n".join(lines) + "\n", encoding="utf-8")
    final = inbox / f"{name}.cmd"
    partial.replace(final)
    return final


def replies(outbox: Path, start: int, file_name: str):
    """Yields the reply lines to that file appended after byte `start`, forever: the caller stops it."""
    offset = start
    pending = b""
    while True:
        if outbox.exists():
            with outbox.open("rb") as stream:
                stream.seek(offset)
                chunk = stream.read()
            offset += len(chunk)
            pending += chunk
            *complete, pending = pending.split(b"\n")
            for raw in complete:
                reply = json.loads(raw)
                if reply.get("file") == file_name:
                    yield reply
        yield None


def withdraw(sent: Path) -> bool:
    """Takes the file out of the inbox. False when the game took it first, or holds it open to read it."""
    try:
        sent.unlink()
    except (FileNotFoundError, PermissionError):
        return False
    return True


def run(folder: Path, lines: list[str], timeout: float, take_deadline: float = TAKE_DEADLINE_SECONDS,
        alive: Callable[[], bool] | None = None) -> int:
    """Sends the lines and prints their replies. `alive` says whether the game's process still runs, when the
    caller knows it: the wait then ends as soon as the game is gone."""
    expected = commands_of(lines)
    if expected == 0:
        print("codriver: no command to send")
        return 0
    outbox = folder / "outbox.jsonl"
    start = outbox.stat().st_size if outbox.exists() else 0
    name = time.strftime("%Y%m%d-%H%M%S") + f"-{os.getpid()}"
    sent = send(folder, name, lines)
    # A file nobody took must not stay behind, whichever wait ends first: the next game would run it.
    take_seconds = min(take_deadline, timeout)
    began = time.monotonic()
    answered = failed = skipped = 0
    try:
        for reply in replies(outbox, start, sent.name):
            if reply is None:
                elapsed = time.monotonic() - began
                if answered == 0 and elapsed > take_seconds and withdraw(sent):
                    print(f"codriver: {sent.name} not taken after {take_seconds:g} s: is the game running with OTH.CoDriver?")
                    return 2
                if elapsed > timeout:
                    print(f"codriver: timed out after {timeout:g} s, {answered} of {expected} replies")
                    return 1
                if alive is not None and not alive():
                    print(f"codriver: the game's process ended, {answered} of {expected} replies")
                    return 2
                time.sleep(POLL_SECONDS)
                continue
            print(json.dumps(reply, ensure_ascii=False))
            answered += 1
            if reply.get("skipped"):
                skipped += 1
            elif not reply.get("ok"):
                failed += 1
            if answered == expected:
                break
    finally:
        if not withdraw(sent) and sent.exists():
            print(f"codriver: WARNING: {sent} could not be withdrawn: the next game would run it")
    print(f"codriver: {answered} replies, {failed} failed, {skipped} not run")
    return 1 if failed or skipped else 0


def main() -> int:
    # Replies carry the card's texts ("FRONT →"): a console in a legacy code page could not print them.
    sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("file", nargs="?", type=Path, help="a command file, one command per line")
    parser.add_argument("-c", dest="commands", action="append", default=[], help="a command line; may be repeated")
    parser.add_argument("--timeout", type=float, default=120, help="seconds to wait for every reply")
    arguments = parser.parse_args()
    lines = list(arguments.commands)
    if arguments.file:
        lines = arguments.file.read_text(encoding="utf-8").splitlines() + lines
    if not lines:
        parser.error("give a command file or -c <command>")
    game = Path(os.environ.get("OTH_GAME_FOLDER") or STEAM_GAME)
    return run(game / "BepInEx" / "codriver", lines, arguments.timeout)


if __name__ == "__main__":
    sys.exit(main())
