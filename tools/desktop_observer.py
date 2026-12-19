# /// script
# requires-python = ">=3.11"
# dependencies = []
# ///
"""Run a command and record what it puts on the user's desktop: the measure that a game run stays invisible (ADR-015).

    uv run tools/desktop_observer.py uv run tools/game.py run tests/e2e/<step>.cmd

While the command runs, it prints every change of the foreground window with the process that owns it, and
counts the windows of the game's process on this desktop. It only listens and reads: it changes no window.
The run is clean when no window of the game or of Steam took the foreground and the game had no window here;
the foreground changes of the user's own windows are printed and not counted.

Exit code: the command's, or 1 when the command passed and the run was not clean.
"""
from __future__ import annotations

import ctypes
import subprocess
import sys
import time
from ctypes import wintypes

import game_desktop
from game import PROCESS, STEAM_PROCESS

# Steam shows its windows, the "Launching..." one among them, from this process.
RUN_IMAGES = {PROCESS, STEAM_PROCESS, "steamwebhelper.exe"}
EVENT_SYSTEM_FOREGROUND = 0x0003
WINEVENT_OUTOFCONTEXT = 0x0000
PM_REMOVE = 1
POLL_SECONDS = 0.05

user32 = ctypes.WinDLL("user32", use_last_error=True)
WinEventProc = ctypes.WINFUNCTYPE(
    None, wintypes.HANDLE, wintypes.DWORD, wintypes.HWND, wintypes.LONG, wintypes.LONG, wintypes.DWORD, wintypes.DWORD)
user32.SetWinEventHook.argtypes = [
    wintypes.DWORD, wintypes.DWORD, wintypes.HMODULE, WinEventProc, wintypes.DWORD, wintypes.DWORD, wintypes.DWORD]
user32.SetWinEventHook.restype = wintypes.HANDLE
user32.UnhookWinEvent.argtypes = [wintypes.HANDLE]
user32.GetWindowThreadProcessId.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.DWORD)]
user32.GetWindowTextW.argtypes = [wintypes.HWND, wintypes.LPWSTR, ctypes.c_int]
user32.PeekMessageW.argtypes = [ctypes.POINTER(wintypes.MSG), wintypes.HWND, wintypes.UINT, wintypes.UINT, wintypes.UINT]
user32.DispatchMessageW.argtypes = [ctypes.POINTER(wintypes.MSG)]


class Observer:
    def __init__(self) -> None:
        self.foreground_changes = 0
        self.run_foreground_changes = 0
        self.game_windows = 0

    def on_foreground(self, _hook, _event, window, _object, _child, _thread, _time) -> None:
        process_id = wintypes.DWORD()
        user32.GetWindowThreadProcessId(window, ctypes.byref(process_id))
        image = game_desktop.image_of(process_id.value)
        title = ctypes.create_unicode_buffer(128)
        user32.GetWindowTextW(window, title, len(title))
        of_the_run = image.lower() in RUN_IMAGES
        self.foreground_changes += 1
        self.run_foreground_changes += 1 if of_the_run else 0
        now = time.time()
        stamp = time.strftime("%H:%M:%S", time.localtime(now)) + f".{int(now % 1 * 1000):03d}"
        print(f"observer: {stamp} foreground: {image} \"{title.value}\"{' <- of the run' if of_the_run else ''}",
              flush=True)

    def watch(self, command: list[str]) -> int:
        callback = WinEventProc(self.on_foreground)
        hook = user32.SetWinEventHook(
            EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, None, callback, 0, 0, WINEVENT_OUTOFCONTEXT)
        if not hook:
            raise SystemExit(f"observer: SetWinEventHook failed, Windows error {ctypes.get_last_error()}")
        try:
            process = subprocess.Popen(command)
        except OSError as error:
            raise SystemExit(f"observer: cannot start {command[0]}: {error}")
        while process.poll() is None:
            self.look()
            time.sleep(POLL_SECONDS)
        # Once more: what the command did in its last moments is still in the queue.
        self.look()
        user32.UnhookWinEvent(hook)
        return process.returncode

    def look(self) -> None:
        message = wintypes.MSG()
        # Windows delivers the hook's events through this thread's message queue.
        while user32.PeekMessageW(ctypes.byref(message), None, 0, 0, PM_REMOVE):
            user32.DispatchMessageW(ctypes.byref(message))
        self.game_windows = max(self.game_windows, len(game_desktop.windows_of(PROCESS)))


def main() -> int:
    command = sys.argv[1:]
    if not command or command[0] in ("-h", "--help"):
        print(__doc__)
        return 0 if command else 2
    # A window title can hold a character the console's code page lacks.
    sys.stdout.reconfigure(errors="backslashreplace")
    observer = Observer()
    code = observer.watch(command)
    clean = observer.run_foreground_changes == 0 and observer.game_windows == 0
    print(f"observer: {observer.foreground_changes} foreground change(s), {observer.run_foreground_changes} to a window"
          f" of the game or of Steam; {observer.game_windows} window(s) of the game on this desktop:"
          f" {'clean' if clean else 'NOT CLEAN'}; the command exited with {code}")
    return code if code != 0 or clean else 1


if __name__ == "__main__":
    sys.exit(main())
