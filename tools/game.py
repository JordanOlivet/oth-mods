# /// script
# requires-python = ">=3.11"
# dependencies = []
# ///
"""Launch Over the Hill, stop it, or run a command file of OTH.CoDriver between the two, without the user (ADR-013).

The game is started on a Win32 desktop of its own, so it shows nothing on the user's and never takes their
focus (ADR-015). Steam must be running: the game still talks to it.

    uv run tools/game.py launch                       # back up the save, start the game, wait until OTH.CoDriver answers
    uv run tools/game.py stop                         # quit through OTH.CoDriver, kill the game if it does not end
    uv run tools/game.py run tests/e2e/<step>.cmd     # launch, send the file, stop, check its expected log lines
    uv run tools/game.py run <file> <file>            # the same, one start of the game per file, on what the last one left
    uv run tools/game.py backup                       # back up the save and the mods' settings alone

A command file may hold `# expect-log: <regex>` lines: after the game closed, each regex must match a line of
BepInEx/LogOutput.log, or the run fails. The mods' settings (BepInEx/config, UserData/*.cfg) are zipped to
%LOCALAPPDATA%/oth-mods/settings-backups before each launch, and a run puts them back once the game closed, as
it does the names of the mods' DLLs, which OTH.ModSettings changes to turn a mod on or off.
Before each launch the save and the game's settings are zipped to
%LOCALAPPDATA%/oth-mods/save-backups; the 10 newest are kept. To roll back, close the game and unzip one over
%USERPROFILE%/AppData/LocalLow/Funselektor/over the hill/Steam.

Exit code 0 when it went as asked, 1 when a command or an expected line failed, 2 when the game could not be
started, reached or was already running.
"""
from __future__ import annotations

import argparse
import os
import re
import subprocess
import sys
import time
import zipfile
from pathlib import Path

import codriver
import game_desktop

STEAM_APP_ID = 2929250
PROCESS = "over the hill.exe"
STEAM_PROCESS = "steam.exe"
# The arguments of the game's launch configuration in Steam (read in its appcache/appinfo on 2026-12-20): Steam
# passes them at every start, so the game launched here runs as the one the user plays.
STEAM_ARGUMENTS = "-msTessOnce 1"
# Steam sets them for a game it starts. With them the Steam API takes the game as started by Steam; without
# them it asks Steam to start the game again, which would open it on the user's desktop.
STEAM_ENVIRONMENT = {"SteamAppId": str(STEAM_APP_ID), "SteamGameId": str(STEAM_APP_ID)}
SAVE_ROOT = Path(os.environ["USERPROFILE"]) / "AppData" / "LocalLow" / "Funselektor" / "over the hill" / "Steam"
# Screenshots (hundreds of MB) is left out: a run cannot break it.
SAVE_FOLDERS = ("Saves", "Settings")
BACKUP_FOLDER = Path(os.environ["LOCALAPPDATA"]) / "oth-mods" / "save-backups"
SETTINGS_BACKUP_FOLDER = Path(os.environ["LOCALAPPDATA"]) / "oth-mods" / "settings-backups"
BACKUPS_KEPT = 10
# What turns a mod off: its loader passes over the DLL.
DISABLED_SUFFIX = "_disabled"
# BepInEx loads its plugins, then the game shows its menu: the mod reads its inbox from its load on.
READY_SECONDS = 180
QUIT_ANSWER_SECONDS = 15
# Steam takes a few seconds to start the game again when the Steam API asked it to.
RESTART_SECONDS = 15
EXIT_SECONDS = 60
EXPECT_LOG = re.compile(r"^#\s*expect-log:\s*(.+?)\s*$")


def game_folder() -> Path:
    return Path(os.environ.get("OTH_GAME_FOLDER") or codriver.STEAM_GAME)


def mailbox() -> Path:
    return game_folder() / "BepInEx" / "codriver"


def process_runs(image: str) -> bool:
    # tasklist writes in the console's code page, localized: "Information : aucune tâche..." when none runs.
    listing = subprocess.run(
        ["tasklist", "/FI", f"IMAGENAME eq {image}", "/NH"],
        capture_output=True, encoding="oem", errors="replace", check=True,
    ).stdout
    return image in listing.lower()


def running() -> bool:
    return process_runs(PROCESS)


def report_windows() -> None:
    """Says whether the game has a window on the user's desktop, so a run proves it stayed out of their sight.
    One look is enough: the game's windows stay on the desktop its process was started on."""
    count = len(game_desktop.windows_of(PROCESS))
    if count:
        print(f"game: WARNING: {count} window(s) of the game on the user's desktop: it does not run apart")
    else:
        print("game: no window of the game on the user's desktop")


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
    prune(BACKUP_FOLDER)
    return target


def prune(folder: Path) -> None:
    for old in sorted(folder.glob("*.zip"))[:-BACKUPS_KEPT]:
        old.unlink()
        print(f"game: removed the old backup {old.name}, {BACKUPS_KEPT} newest kept")


def settings_files() -> list[Path]:
    folder = game_folder()
    found = [*(folder / "BepInEx" / "config").rglob("*"), *(folder / "UserData").glob("*.cfg")]
    return sorted(path for path in found if path.is_file())


def backup_settings() -> Path:
    SETTINGS_BACKUP_FOLDER.mkdir(parents=True, exist_ok=True)
    target = SETTINGS_BACKUP_FOLDER / (time.strftime("%Y%m%d-%H%M%S") + ".zip")
    files = settings_files()
    with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED) as archive:
        for path in files:
            archive.write(path, path.relative_to(game_folder()).as_posix())
    print(f"game: mods' settings backed up to {target} ({len(files)} files)")
    prune(SETTINGS_BACKUP_FOLDER)
    return target


def restore_settings(source: Path) -> None:
    """Puts back the files the backup holds whose content changed. A file made since then stays."""
    restored = []
    with zipfile.ZipFile(source) as archive:
        for name in archive.namelist():
            path = game_folder() / name
            before = archive.read(name)
            if not path.is_file() or path.read_bytes() != before:
                path.write_bytes(before)
                restored.append(name)
    print(f"game: mods' settings put back: {', '.join(restored) or 'none had changed'}")


def mod_files() -> set[Path]:
    """The mods' DLLs, on and off."""
    folder = game_folder()
    found = [*(folder / "BepInEx" / "plugins").rglob("*.dll*"), *(folder / "Mods").glob("*.dll*")]
    return {path for path in found if path.name.lower().endswith((".dll", ".dll" + DISABLED_SUFFIX))}


def other_name(path: Path) -> Path:
    name = path.name
    return path.with_name(name.removesuffix(DISABLED_SUFFIX) if name.endswith(DISABLED_SUFFIX) else name + DISABLED_SUFFIX)


def restore_mod_names(before: set[Path]) -> bool:
    """Gives the mods' DLLs their names of before the run back. False when they still differ."""
    renamed = sorted(path for path in before - mod_files() if other_name(path).is_file())
    for path in renamed:
        other_name(path).rename(path)
    after = mod_files()
    if after != before:
        print(f"game: WARNING: the mods' DLLs differ from before the run: {', '.join(str(path) for path in sorted(after ^ before))}")
        return False
    print(f"game: mods' DLLs named as before the run: {', '.join(path.name for path in renamed) or 'none had changed'}")
    return True


def launch() -> int:
    return start()[0]


def start() -> tuple[int, game_desktop.Started | None]:
    """Launches the game; returns launch's exit code and the game's process when it is ready."""
    if running():
        print("game: the game is already running: stop it first, or drive it with tools/codriver.py")
        return 2, None
    if not process_runs(STEAM_PROCESS):
        print("game: Steam is not running: start it and log in, the game needs it")
        return 2, None
    plugin = game_folder() / "BepInEx" / "plugins" / "OTH.CoDriver.dll"
    if not plugin.is_file():
        print(f"game: no test mod at {plugin}: nothing would answer, and nobody would see the game run")
        return 2, None
    # The mod creates its inbox at its first load; the first command file is written before that.
    inbox = mailbox() / "inbox"
    inbox.mkdir(parents=True, exist_ok=True)
    # A file left by an interrupted codriver.py would run at the game's start, ahead of the new one.
    for stale in sorted([*inbox.glob("*.cmd"), *inbox.glob("*.part")]):
        stale.unlink()
        print(f"game: removed {stale.name}, left in the inbox by an earlier run")
    backup()
    started = time.time()
    try:
        game = game_desktop.start(game_folder() / PROCESS, STEAM_ARGUMENTS, STEAM_ENVIRONMENT)
    except OSError as error:
        print(f"game: could not start the game on its desktop: {error}")
        return 2, None
    print(f"game: started at {time.strftime('%H:%M:%S')} on the desktop {game_desktop.NAME}, apart from the"
          f" user's (process {game.process_id})")
    try:
        code = codriver.run(mailbox(), ["state"], READY_SECONDS, take_deadline=READY_SECONDS, alive=game.alive)
    except BaseException:
        # Whatever ends the tool here (Ctrl+C, an error) must not leave a game nobody sees.
        print("game: interrupted before the game answered: killing it")
        kill()
        raise
    if not game.alive():
        print(f"game: the process ended by itself, exit code {game.exit_code():#x}: read BepInEx/LogOutput.log")
        if wait_for(running, RESTART_SECONDS):
            print("game: another game process runs: Steam started it again, on the user's desktop: killing it")
            kill()
        return 2, None
    if code != 0:
        print(f"game: OTH.CoDriver did not answer within {READY_SECONDS} s: killing the game, which nobody sees;"
              " read BepInEx/LogOutput.log")
        kill()
        return 2, None
    print(f"game: ready after {time.time() - started:.0f} s")
    return 0, game


def kill() -> None:
    subprocess.run(["taskkill", "/F", "/IM", PROCESS], check=False, capture_output=True)
    if not wait_for(lambda: not running(), 10):
        print(f"game: WARNING: {PROCESS} still runs after taskkill")


def stop() -> int:
    if not running():
        print("game: not running")
        return 0
    codriver.run(mailbox(), ["quit"], QUIT_ANSWER_SECONDS)
    if wait_for(lambda: not running(), EXIT_SECONDS):
        print("game: closed")
        return 0
    print(f"game: WARNING: still running {EXIT_SECONDS} s after quit, killed; the log may lack its last lines")
    kill()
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


def run(files: list[Path], timeout: float) -> int:
    settings = backup_settings()
    names = mod_files()
    result = 0
    named = False
    try:
        for file in files:
            result = play(file, timeout)
            if result != 0:
                break
    finally:
        if running():
            print(f"game: the game still runs: the mods' settings and DLL names are not put back; the settings are in {settings}")
        else:
            restore_settings(settings)
            named = restore_mod_names(names)
    return result or (0 if named else 1)


def play(file: Path, timeout: float) -> int:
    lines = file.read_text(encoding="utf-8").splitlines()
    code, game = start()
    if game is None:
        # start() kills a game it started and could not use; a game already running is the user's, left alone.
        return code
    try:
        sent = codriver.run(mailbox(), lines, timeout, alive=game.alive)
        report_windows()
    except BaseException:
        # Whatever ends the run (Ctrl+C, an error), the game nobody sees does not stay running. A quit would wait
        # behind the file's last commands, and a second Ctrl+C would leave the game up: it is killed at once.
        print("game: run interrupted: killing the game, which nobody sees")
        kill()
        raise
    stopped = stop()
    logged = check_log(expected_log_lines(lines))
    result = 1 if sent or stopped or logged else 0
    print(f"game: run of {file.name} {'passed' if result == 0 else 'FAILED'}")
    return result


def main() -> int:
    # Replies carry the card's texts ("FRONT →"): a console in a legacy code page could not print them.
    sys.stdout.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("action", choices=["launch", "stop", "run", "backup"])
    parser.add_argument("files", nargs="*", type=Path, help="the command files of run, one start of the game each")
    parser.add_argument("--timeout", type=float, default=300, help="seconds run waits for the file's replies")
    arguments = parser.parse_args()
    if arguments.action == "run":
        if not arguments.files:
            parser.error("run takes a command file")
        return run(arguments.files, arguments.timeout)
    if arguments.action == "backup":
        if running():
            print("game: the game is running and may be writing its save: stop it before a backup")
            return 2
        backup()
        backup_settings()
        return 0
    if arguments.action == "launch":
        backup_settings()
        return launch()
    return stop()


if __name__ == "__main__":
    sys.exit(main())
