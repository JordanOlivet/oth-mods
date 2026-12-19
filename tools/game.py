# /// script
# requires-python = ">=3.11"
# dependencies = []
# ///
"""Launch Over the Hill, stop it, or run a command file of OTH.CoDriver between the two, without the user (ADR-013).

    uv run tools/game.py launch                       # back up the save, start the game, wait until OTH.CoDriver answers
    uv run tools/game.py stop                         # quit through OTH.CoDriver, kill the game if it does not end
    uv run tools/game.py run tests/e2e/<step>.cmd     # launch, send the file, stop, check its expected log lines
    uv run tools/game.py backup                       # back up the save alone

A command file may hold `# expect-log: <regex>` lines: after the game closed, each regex must match a line of
BepInEx/LogOutput.log, or the run fails. Before each launch the save and the settings are zipped to
%LOCALAPPDATA%/oth-mods/save-backups; the 10 newest are kept. To roll back, close the game and unzip one over
%USERPROFILE%/AppData/LocalLow/Funselektor/over the hill/Steam.

Exit code 0 when it went as asked, 1 when a command or an expected line failed, 2 when the game could not be
started, reached or was already running.
"""
from __future__ import annotations

import argparse
import ctypes
import os
import re
import subprocess
import sys
import time
import zipfile
from ctypes import wintypes
from pathlib import Path

import codriver

STEAM_APP_ID = 2929250
PROCESS = "over the hill.exe"
SAVE_ROOT = Path(os.environ["USERPROFILE"]) / "AppData" / "LocalLow" / "Funselektor" / "over the hill" / "Steam"
# Screenshots (hundreds of MB) is left out: a run cannot break it.
SAVE_FOLDERS = ("Saves", "Settings")
BACKUP_FOLDER = Path(os.environ["LOCALAPPDATA"]) / "oth-mods" / "save-backups"
BACKUPS_KEPT = 10
PROCESS_START_SECONDS = 60
# BepInEx loads its plugins, then the game shows its menu: the mod reads its inbox from its load on.
READY_SECONDS = 180
QUIT_ANSWER_SECONDS = 15
EXIT_SECONDS = 60
EXPECT_LOG = re.compile(r"^#\s*expect-log:\s*(.+?)\s*$")


def game_folder() -> Path:
    return Path(os.environ.get("OTH_GAME_FOLDER") or codriver.STEAM_GAME)


def mailbox() -> Path:
    return game_folder() / "BepInEx" / "codriver"


def running() -> bool:
    # tasklist writes in the console's code page, localized: "Information : aucune tâche..." when none runs.
    listing = subprocess.run(
        ["tasklist", "/FI", f"IMAGENAME eq {PROCESS}", "/NH"],
        capture_output=True, encoding="oem", errors="replace", check=True,
    ).stdout
    return PROCESS in listing.lower()


def game_window() -> int | None:
    """The game's visible top level window, or None before it has one."""
    pids = set()
    listing = subprocess.run(
        ["tasklist", "/FI", f"IMAGENAME eq {PROCESS}", "/FO", "CSV", "/NH"],
        capture_output=True, encoding="oem", errors="replace", check=True,
    ).stdout
    for line in listing.splitlines():
        fields = line.strip('"').split('","')
        if len(fields) > 1 and fields[0].lower() == PROCESS:
            pids.add(int(fields[1]))
    user32 = ctypes.windll.user32
    found: list[int] = []

    def visit(hwnd, _):
        pid = wintypes.DWORD()
        user32.GetWindowThreadProcessId(hwnd, ctypes.byref(pid))
        if pid.value in pids and user32.IsWindowVisible(hwnd) and user32.GetWindowTextLengthW(hwnd) > 0:
            found.append(hwnd)
        return True

    user32.EnumWindows(ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)(visit), 0)
    return found[0] if found else None


def send_to_back(previous: int) -> None:
    """Puts the game's window behind the others and gives the focus back to the window the user had, so a run
    does not take the screen (ADR-013); OTH.CoDriver keeps the game running unfocused."""
    hwnd = game_window()
    if hwnd is None:
        print("game: WARNING: no game window found to send behind; it may hold the focus")
        return
    user32 = ctypes.windll.user32
    hwnd_bottom, no_size, no_move, no_activate = 1, 0x1, 0x2, 0x10
    user32.SetWindowPos(hwnd, hwnd_bottom, 0, 0, 0, 0, no_size | no_move | no_activate)
    if previous:
        give_focus(previous)


def give_focus(window: int) -> None:
    """Gives the focus to that window. Windows refuses SetForegroundWindow to a process that is not in the
    foreground, as this one is not once the game took the screen; a thread attached to the input of the
    foreground window's thread shares its right to change the focus."""
    user32 = ctypes.windll.user32
    foreground_thread = user32.GetWindowThreadProcessId(user32.GetForegroundWindow(), None)
    own_thread = ctypes.windll.kernel32.GetCurrentThreadId()
    attached = foreground_thread != own_thread and user32.AttachThreadInput(own_thread, foreground_thread, True)
    try:
        user32.BringWindowToTop(window)
        user32.SetForegroundWindow(window)
    finally:
        if attached:
            user32.AttachThreadInput(own_thread, foreground_thread, False)
    if user32.GetForegroundWindow() == window:
        print("game: focus given back to the previous window")
    else:
        print("game: WARNING: Windows refused to give the focus back to the previous window")


def report_focus() -> None:
    """Says whether the game holds the focus, so a run proves it left the user's window in front."""
    game = game_window()
    holds = game is not None and ctypes.windll.user32.GetForegroundWindow() == game
    print(f"game: {'WARNING: the game holds the focus' if holds else 'the game runs behind the focused window'}")


def wait_for(condition, seconds: float) -> bool:
    deadline = time.monotonic() + seconds
    while time.monotonic() < deadline:
        if condition():
            return True
        time.sleep(1)
    return condition()


def backup() -> Path:
    if not SAVE_ROOT.is_dir():
        raise SystemExit(f"game: no save folder at {SAVE_ROOT}")
    BACKUP_FOLDER.mkdir(parents=True, exist_ok=True)
    target = BACKUP_FOLDER / (time.strftime("%Y%m%d-%H%M%S") + ".zip")
    files = 0
    with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED) as archive:
        for account in sorted(path for path in SAVE_ROOT.iterdir() if path.is_dir()):
            for name in SAVE_FOLDERS:
                for path in sorted((account / name).rglob("*")):
                    if path.is_file():
                        archive.write(path, path.relative_to(SAVE_ROOT))
                        files += 1
    if files == 0:
        target.unlink()
        raise SystemExit(f"game: nothing to back up under {SAVE_ROOT}")
    print(f"game: save backed up to {target} ({files} files, {target.stat().st_size / 1e6:.1f} MB)")
    for old in sorted(BACKUP_FOLDER.glob("*.zip"))[:-BACKUPS_KEPT]:
        old.unlink()
        print(f"game: removed the old backup {old.name}, {BACKUPS_KEPT} newest kept")
    return target


def launch() -> int:
    if running():
        print("game: the game is already running: stop it first, or drive it with tools/codriver.py")
        return 2
    backup()
    previous = ctypes.windll.user32.GetForegroundWindow()
    started = time.time()
    os.startfile(f"steam://rungameid/{STEAM_APP_ID}")
    print(f"game: launched through Steam at {time.strftime('%H:%M:%S')}, waiting for the process")
    if not wait_for(running, PROCESS_START_SECONDS):
        print(f"game: no {PROCESS} after {PROCESS_START_SECONDS} s: is Steam running and logged in?")
        return 2
    if wait_for(lambda: game_window() is not None, PROCESS_START_SECONDS):
        send_to_back(previous)
    code = codriver.run(mailbox(), ["state"], READY_SECONDS, take_deadline=READY_SECONDS)
    if code != 0:
        print(f"game: OTH.CoDriver did not answer within {READY_SECONDS} s: read BepInEx/LogOutput.log")
        return 2
    # The game can take the focus again while it loads (its splash, its first menu).
    send_to_back(previous)
    print(f"game: ready after {time.time() - started:.0f} s")
    return 0


def stop() -> int:
    if not running():
        print("game: not running")
        return 0
    codriver.run(mailbox(), ["quit"], QUIT_ANSWER_SECONDS)
    if wait_for(lambda: not running(), EXIT_SECONDS):
        print("game: closed")
        return 0
    print(f"game: WARNING: still running {EXIT_SECONDS} s after quit, killed; the log may lack its last lines")
    subprocess.run(["taskkill", "/F", "/IM", PROCESS], check=False)
    wait_for(lambda: not running(), 10)
    return 1


def expected_log_lines(lines: list[str]) -> list[str]:
    return [match.group(1) for line in lines if (match := EXPECT_LOG.match(line.strip()))]


def check_log(patterns: list[str]) -> int:
    log = (game_folder() / "BepInEx" / "LogOutput.log").read_text(encoding="utf-8", errors="replace").splitlines()
    missing = 0
    for pattern in patterns:
        found = next((line for line in log if re.search(pattern, line)), None)
        if found is None:
            missing += 1
            print(f"game: expected log line not found: {pattern}")
        else:
            print(f"game: log has: {found.strip()}")
    return 1 if missing else 0


def run(file: Path, timeout: float) -> int:
    lines = file.read_text(encoding="utf-8").splitlines()
    code = launch()
    if code != 0:
        stop()
        return code
    sent = codriver.run(mailbox(), lines, timeout)
    report_focus()
    stopped = stop()
    logged = check_log(expected_log_lines(lines))
    result = 1 if sent or stopped or logged else 0
    print(f"game: run of {file.name} {'passed' if result == 0 else 'FAILED'}")
    return result


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("action", choices=["launch", "stop", "run", "backup"])
    parser.add_argument("file", nargs="?", type=Path, help="the command file of run")
    parser.add_argument("--timeout", type=float, default=300, help="seconds run waits for the file's replies")
    arguments = parser.parse_args()
    if arguments.action == "run":
        if arguments.file is None:
            parser.error("run takes a command file")
        return run(arguments.file, arguments.timeout)
    if arguments.action == "backup":
        backup()
        return 0
    return launch() if arguments.action == "launch" else stop()


if __name__ == "__main__":
    sys.exit(main())
