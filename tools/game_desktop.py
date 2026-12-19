"""The Win32 desktop the game runs on when tools/game.py launches it, apart from the user's (ADR-015).

Windows shows one desktop at a time, the one that receives the user's input, and window messages do not cross
from one desktop to another: a process started on a desktop of its own puts no window, no taskbar button and
no foreground change on the user's, whatever it does with its windows. Its sound still plays.
"""
from __future__ import annotations

import ctypes
import os
from ctypes import wintypes
from dataclasses import dataclass
from pathlib import Path

NAME = "oth-mods-game"
GENERIC_ALL = 0x10000000
WAIT_TIMEOUT = 258
PROCESS_QUERY_LIMITED_INFORMATION = 0x1000

user32 = ctypes.WinDLL("user32", use_last_error=True)
kernel32 = ctypes.WinDLL("kernel32", use_last_error=True)


class StartupInfo(ctypes.Structure):
    _fields_ = [
        ("cb", wintypes.DWORD), ("lpReserved", wintypes.LPWSTR), ("lpDesktop", wintypes.LPWSTR),
        ("lpTitle", wintypes.LPWSTR), ("dwX", wintypes.DWORD), ("dwY", wintypes.DWORD),
        ("dwXSize", wintypes.DWORD), ("dwYSize", wintypes.DWORD), ("dwXCountChars", wintypes.DWORD),
        ("dwYCountChars", wintypes.DWORD), ("dwFillAttribute", wintypes.DWORD), ("dwFlags", wintypes.DWORD),
        ("wShowWindow", wintypes.WORD), ("cbReserved2", wintypes.WORD), ("lpReserved2", ctypes.c_void_p),
        ("hStdInput", wintypes.HANDLE), ("hStdOutput", wintypes.HANDLE), ("hStdError", wintypes.HANDLE),
    ]


class ProcessInformation(ctypes.Structure):
    _fields_ = [("hProcess", wintypes.HANDLE), ("hThread", wintypes.HANDLE),
                ("dwProcessId", wintypes.DWORD), ("dwThreadId", wintypes.DWORD)]


EnumWindowsProc = ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)

user32.CreateDesktopW.argtypes = [wintypes.LPCWSTR, wintypes.LPCWSTR, ctypes.c_void_p, wintypes.DWORD,
                                  wintypes.DWORD, ctypes.c_void_p]
user32.CreateDesktopW.restype = wintypes.HANDLE
user32.EnumWindows.argtypes = [EnumWindowsProc, wintypes.LPARAM]
user32.GetWindowThreadProcessId.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.DWORD)]
user32.GetWindowThreadProcessId.restype = wintypes.DWORD
kernel32.CreateProcessW.argtypes = [
    wintypes.LPCWSTR, wintypes.LPWSTR, ctypes.c_void_p, ctypes.c_void_p, wintypes.BOOL, wintypes.DWORD,
    ctypes.c_void_p, wintypes.LPCWSTR, ctypes.POINTER(StartupInfo), ctypes.POINTER(ProcessInformation)]
kernel32.GetExitCodeProcess.argtypes = [wintypes.HANDLE, ctypes.POINTER(wintypes.DWORD)]
kernel32.WaitForSingleObject.argtypes = [wintypes.HANDLE, wintypes.DWORD]
kernel32.WaitForSingleObject.restype = wintypes.DWORD
kernel32.OpenProcess.argtypes = [wintypes.DWORD, wintypes.BOOL, wintypes.DWORD]
kernel32.OpenProcess.restype = wintypes.HANDLE
kernel32.QueryFullProcessImageNameW.argtypes = [
    wintypes.HANDLE, wintypes.DWORD, wintypes.LPWSTR, ctypes.POINTER(wintypes.DWORD)]
kernel32.CloseHandle.argtypes = [wintypes.HANDLE]


@dataclass
class Started:
    """A process started on the desktop. It keeps the desktop's handle: Windows destroys a desktop that has
    neither a handle nor a thread, and the new process joins it by name only at its first window call."""
    process_id: int
    process_handle: int
    desktop_handle: int

    def alive(self) -> bool:
        return kernel32.WaitForSingleObject(self.process_handle, 0) == WAIT_TIMEOUT

    def exit_code(self) -> int:
        """The exit code of the process once it ended."""
        code = wintypes.DWORD()
        if not kernel32.GetExitCodeProcess(self.process_handle, ctypes.byref(code)):
            raise OSError(f"GetExitCodeProcess failed, Windows error {ctypes.get_last_error()}")
        return code.value


def start(executable: Path, arguments: str, environment: dict[str, str]) -> Started:
    """Starts the executable on the desktop, in its own folder, with those variables added to this process's
    environment, which the new process inherits."""
    desktop = user32.CreateDesktopW(NAME, None, None, 0, GENERIC_ALL, None)
    if not desktop:
        raise OSError(f"CreateDesktopW({NAME}) failed, Windows error {ctypes.get_last_error()}")
    os.environ.update(environment)
    startup = StartupInfo()
    startup.cb = ctypes.sizeof(StartupInfo)
    # WinSta0 is the interactive window station, the one the user's own desktop belongs to.
    startup.lpDesktop = f"WinSta0\\{NAME}"
    process = ProcessInformation()
    command_line = ctypes.create_unicode_buffer(f'"{executable}" {arguments}')
    created = kernel32.CreateProcessW(str(executable), command_line, None, None, False, 0, None,
                                      str(executable.parent), ctypes.byref(startup), ctypes.byref(process))
    if not created:
        raise OSError(f"CreateProcessW({executable}) failed, Windows error {ctypes.get_last_error()}")
    kernel32.CloseHandle(process.hThread)
    return Started(process.dwProcessId, process.hProcess, desktop)


def image_of(process_id: int) -> str:
    """The executable's file name of that process, or "?" when Windows does not let this process read it."""
    handle = kernel32.OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, False, process_id)
    if not handle:
        return "?"
    buffer = ctypes.create_unicode_buffer(1024)
    size = wintypes.DWORD(len(buffer))
    found = kernel32.QueryFullProcessImageNameW(handle, 0, buffer, ctypes.byref(size))
    kernel32.CloseHandle(handle)
    return Path(buffer.value).name if found else "?"


def windows_of(image: str) -> list[int]:
    """The top level windows, shown or not, of the processes of that image on the caller's desktop: EnumWindows
    sees no other desktop."""
    # Within this one call only: Windows gives the number of a process that ended to a new one.
    images: dict[int, str] = {}
    found: list[int] = []

    def visit(window, _):
        process_id = wintypes.DWORD()
        user32.GetWindowThreadProcessId(window, ctypes.byref(process_id))
        if process_id.value not in images:
            images[process_id.value] = image_of(process_id.value)
        if images[process_id.value].lower() == image.lower():
            found.append(window)
        return True

    if not user32.EnumWindows(EnumWindowsProc(visit), 0):
        raise OSError(f"EnumWindows failed, Windows error {ctypes.get_last_error()}")
    return found
