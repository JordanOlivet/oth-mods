"""Unit tests of how long tools/steam_hold.py keeps Steam waiting, with the clock and Steam made up. Windows only, as the tool."""
import io
import os
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools"))

if sys.platform == "win32":
    import steam_hold


@unittest.skipUnless(sys.platform == "win32", "game.py starts a Windows game")
class SteamHoldTest(unittest.TestCase):
    def setUp(self) -> None:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.marker = Path(temporary.name) / "run-in-progress.txt"
        self.now = 0.0
        self.marker_goes_at = float("inf")
        self.game_known_at = 0.0
        self.reads = 0

    def sleep(self, seconds: float) -> None:
        self.now += seconds
        if self.now >= self.marker_goes_at:
            self.marker.unlink(missing_ok=True)

    def pending_game(self) -> int | None:
        self.reads += 1
        return 42 if self.now >= self.game_known_at else None

    def held_for(self, game_ends_at: float) -> float:
        with mock.patch.object(steam_hold.time, "sleep", self.sleep), mock.patch.object(steam_hold.time, "monotonic", lambda: self.now):
            steam_hold.follow(self.marker, self.pending_game, lambda _: self.now < game_ends_at)
        return self.now

    def test_holds_until_the_save_is_put_back(self) -> None:
        self.marker.touch()
        self.marker_goes_at = 510
        self.assertAlmostEqual(510, self.held_for(game_ends_at=500), delta=1)

    def test_the_marker_is_no_longer_read_once_the_game_is_known(self) -> None:
        self.marker.touch()
        self.game_known_at = 10
        self.marker_goes_at = 510
        self.assertAlmostEqual(510, self.held_for(game_ends_at=500), delta=1)
        self.assertLess(self.reads, 20)

    def test_lets_go_after_a_cut_run(self) -> None:
        self.marker.touch()
        expected = 500 + steam_hold.WITHOUT_GAME_SECONDS
        self.assertAlmostEqual(expected, self.held_for(game_ends_at=500), delta=2)

    def test_holds_long_enough_for_steam_to_see_it_when_no_run_is_pending(self) -> None:
        self.assertEqual(steam_hold.SHORTEST_HOLD_SECONDS, self.held_for(game_ends_at=0))

    def test_the_game_runs_only_under_its_own_name(self) -> None:
        self.assertTrue(steam_hold.runs(os.getpid(), steam_hold.game_desktop.image_of(os.getpid())))
        self.assertFalse(steam_hold.runs(os.getpid(), "over the hill.exe"))

    def test_the_marker_names_the_game_or_nothing(self) -> None:
        self.assertIsNone(steam_hold.pending_game(self.marker))
        self.marker.write_text("backup.zip\n", encoding="utf-8")
        self.assertIsNone(steam_hold.pending_game(self.marker))
        self.marker.write_text("backup.zip\n42\n", encoding="utf-8")
        self.assertEqual(42, steam_hold.pending_game(self.marker))

    def test_no_console_window_opens(self) -> None:
        # Its own child asks: a virtual environment's python.exe starts the real one the same way.
        ask = "import ctypes; print('console window', ctypes.windll.kernel32.GetConsoleWindow())"
        script = self.marker.with_name("ask.py")
        script.write_text(f"import subprocess, sys\nsubprocess.run([sys.executable, '-c', {ask!r}])\n", encoding="utf-8")
        with mock.patch.object(steam_hold, "__file__", str(script)), self.assertRaisesRegex(OSError, "console window 0"):
            steam_hold.start(self.marker, self.marker, "game.exe", {})

    def test_the_process_that_holds_is_named(self) -> None:
        script = self.marker.with_name("hold.py")
        script.write_text("print('a word of Steam')\nprint('holding 42')\n", encoding="utf-8")
        # The process starts in its marker's folder, and may outlive this test: not in the one the test removes.
        elsewhere = Path(tempfile.gettempdir()) / "no-run.txt"
        with mock.patch.object(steam_hold, "__file__", str(script)):
            self.assertEqual(42, steam_hold.start(self.marker, elsewhere, "game.exe", {}))

    def test_the_hold_says_its_own_number(self) -> None:
        library = mock.Mock()
        library.SteamAPI_InitFlat.return_value = 0
        console = io.TextIOWrapper(io.BytesIO(), encoding="utf-8")
        with (mock.patch.object(steam_hold.ctypes, "CDLL", return_value=library), mock.patch.object(steam_hold, "follow"),
              mock.patch.object(sys, "argv", ["steam_hold.py", "steam.dll", str(self.marker), "game.exe"]),
              mock.patch.object(sys, "stdout", console)):
            self.assertEqual(0, steam_hold.main())
        self.assertEqual(f"holding {os.getpid()}", console.buffer.getvalue().decode().strip())

    def test_a_hold_is_seen_until_its_process_ends(self) -> None:
        with subprocess.Popen([sys.executable, "-c", "input()"], stdin=subprocess.PIPE) as process:
            self.assertTrue(steam_hold.holds(process.pid))
            process.kill()
            process.wait()
            self.assertFalse(steam_hold.holds(process.pid))

    def test_a_number_given_to_another_program_is_no_hold(self) -> None:
        with mock.patch.object(steam_hold.game_desktop, "image_of", lambda _: "notepad.exe"):
            self.assertFalse(steam_hold.holds(42))

    def test_a_library_that_cannot_be_loaded_is_said(self) -> None:
        with self.assertRaisesRegex(OSError, "Steam was not told"):
            steam_hold.start(self.marker.with_name("missing.dll"), self.marker, "game.exe", {})


if __name__ == "__main__":
    unittest.main()
