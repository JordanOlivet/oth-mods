"""Keeps Steam Cloud waiting while a run of tools/game.py uses the player's save (ADR-025).

Steam syncs a game's save when the last process it follows for that game ends. This file, started as a process of its
own, tells Steam it is Over the Hill, through the game's own steam_api64.dll, and ends once the save is put back: what
Steam then uploads is the player's save, never the run's.
"""
from __future__ import annotations

import ctypes
import os
import subprocess
import sys
import threading
import time
from collections.abc import Callable
from pathlib import Path

import game_desktop

HOLDING = "holding"
START_SECONDS = 15
POLL_SECONDS = 0.5
# Shorter, Steam might not have followed the process yet, and would not sync at its end.
SHORTEST_HOLD_SECONDS = 3
# A run that was cut never puts the save back by itself. While this process lives, Steam takes the game as running and
# does not let the player start it.
WITHOUT_GAME_SECONDS = 60


def start(library: Path, marker: Path, image: str, environment: dict[str, str]) -> int:
    """Returns the new process once Steam follows it; it outlives this one: `launch` and `stop` are two of them.
    It ends when `marker`, the file of the pending run, is gone; at once, or nearly, when no run is pending."""
    process = subprocess.Popen(
        [sys.executable, str(Path(__file__).resolve()), str(library), str(marker), image],
        env={**os.environ, **environment}, cwd=marker.parent,
        # A console of its own, without a window: a Ctrl+C meant for the tool does not reach it, and nothing shows on the
        # user's desktop. With no console at all, the real Python a virtual environment's python.exe starts opens a window.
        # No pipe but its own: it would keep the caller's open.
        creationflags=subprocess.CREATE_NO_WINDOW, stdin=subprocess.DEVNULL, stdout=subprocess.PIPE,
        stderr=subprocess.DEVNULL, encoding="utf-8", errors="replace",
    )
    deadline = threading.Timer(START_SECONDS, process.kill)
    deadline.start()
    said = []
    try:
        for line in process.stdout:
            word, _, process_id = line.strip().partition(" ")
            if word == HOLDING:
                # Its own number, not Popen's: a virtual environment's python.exe starts the real one.
                return int(process_id)
            said.append(line.strip())
    finally:
        deadline.cancel()
        process.stdout.close()
    raise OSError(f"Steam was not told that the game runs: {' '.join(said) or f'no answer within {START_SECONDS} s'}")


def follow(marker: Path, pending_game: Callable[[], int | None], runs: Callable[[int], bool]) -> None:
    """Returns when no run is pending any more, or when the pending one was cut."""
    game = pending_game()
    time.sleep(SHORTEST_HOLD_SECONDS)
    last_seen = time.monotonic()
    while marker.exists():
        now = time.monotonic()
        # Read until known, then never again: Windows refuses to delete a file someone reads, and the tool deletes
        # this one once the save is put back.
        if game is None:
            game = pending_game()
        if game is not None and runs(game):
            last_seen = now
        elif now - last_seen > WITHOUT_GAME_SECONDS:
            return
        time.sleep(POLL_SECONDS)


def pending_game(marker: Path) -> int | None:
    """The process of the pending run's game, None while the marker does not name it or cannot be read: ending on that
    error would let Steam sync the run's save."""
    try:
        lines = marker.read_text(encoding="utf-8").splitlines()
    except OSError:
        return None
    return int(lines[1]) if len(lines) > 1 else None


def runs(process_id: int, image: str) -> bool:
    """Whether that process is the game: Windows gives the number of an ended one to a new one."""
    return game_desktop.image_of(process_id).lower() == image.lower()


def holds(process_id: int) -> bool:
    """Whether that process, one `start` returned, still holds Steam. Wrong when it ended and Windows gave its number to
    another Python: rare, and only a warning is missed."""
    return game_desktop.image_of(process_id).lower().startswith("python")


def main() -> int:
    library, marker, image = sys.argv[1], Path(sys.argv[2]), sys.argv[3]
    sys.stdout.reconfigure(encoding="utf-8")
    try:
        steam = ctypes.CDLL(library)
        reason = ctypes.create_string_buffer(1024)
        code = steam.SteamAPI_InitFlat(reason)
    except (OSError, AttributeError) as error:
        print(error, flush=True)
        return 1
    if code != 0:
        print(f"SteamAPI_InitFlat answered {code}: {reason.value.decode(errors='replace')}", flush=True)
        return 1
    print(HOLDING, os.getpid(), flush=True)
    follow(marker, lambda: pending_game(marker), lambda process_id: runs(process_id, image))
    steam.SteamAPI_Shutdown()
    return 0


if __name__ == "__main__":
    sys.exit(main())
