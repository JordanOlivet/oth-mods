"""Unit tests of how tools/game.py puts the save back, with the game and the save made up. Windows only, as the tool."""
import contextlib
import io
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools"))

if sys.platform == "win32":
    import game
    from save_backup import SaveBackups

GAME_PROCESS = 42


@unittest.skipUnless(sys.platform == "win32", "game.py starts a Windows game")
class PutSaveBackTest(unittest.TestCase):
    def setUp(self) -> None:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        base = Path(temporary.name)
        self.profile = base / "save" / "1234" / "Saves" / "Player1.json"
        self.profile.parent.mkdir(parents=True)
        self.profile.write_text("before", encoding="utf-8")
        self.saves = SaveBackups(base / "save", base / "backups", None)
        self.processes: list[int] = []
        redirection = contextlib.redirect_stdout(io.StringIO())
        redirection.__enter__()
        self.addCleanup(redirection.__exit__, None, None, None)
        for name, value in {
            "save_backups": lambda: self.saves,
            "running": lambda: bool(self.processes),
            "game_process_ids": lambda: self.processes,
            "close": self.close,
        }.items():
            patch = mock.patch.object(game, name, value)
            patch.start()
            self.addCleanup(patch.stop)
        self.close_code = 0

    def close(self) -> int:
        self.processes = []
        return self.close_code

    def launch(self, process: int = GAME_PROCESS) -> None:
        self.saves.begin()
        self.saves.started(GAME_PROCESS)
        self.processes = [process]
        self.profile.write_text("after", encoding="utf-8")

    def saved(self) -> str:
        return self.profile.read_text(encoding="utf-8")

    def test_stop_puts_the_save_back(self) -> None:
        self.launch()
        self.assertEqual(0, game.stop())
        self.assertEqual("before", self.saved())

    def test_stop_puts_the_save_back_after_a_kill(self) -> None:
        self.launch()
        self.close_code = 1
        self.assertEqual(1, game.stop())
        self.assertEqual("before", self.saved())

    def test_stop_leaves_the_players_own_game_alone(self) -> None:
        self.launch(process=7)
        self.assertEqual(2, game.stop())
        self.assertEqual([7], self.processes)
        self.assertEqual("after", self.saved())

    def test_stop_leaves_a_game_alone_when_no_run_is_pending(self) -> None:
        self.processes = [7]
        self.assertEqual(2, game.stop())
        self.assertEqual([7], self.processes)

    def test_stop_without_a_game_leaves_the_choice(self) -> None:
        self.launch()
        self.processes = []
        self.assertEqual(2, game.stop())
        self.assertEqual("after", self.saved())

    def test_a_game_that_will_not_close_keeps_the_run_pending(self) -> None:
        self.launch()
        with mock.patch.object(game, "close", lambda: 1):
            game.stop()
        self.assertIsNotNone(self.saves.pending())
        self.assertEqual("after", self.saved())

    def test_a_file_puts_the_save_back_even_when_interrupted(self) -> None:
        def interrupted(*_: object) -> int:
            self.launch()
            self.processes = []
            raise KeyboardInterrupt

        file = self.profile.parents[3] / "a.cmd"
        file.write_text("state", encoding="utf-8")
        with mock.patch.object(game, "play_on_borrowed_save", interrupted), self.assertRaises(KeyboardInterrupt):
            game.play(file, 1)
        self.assertEqual("before", self.saved())


if __name__ == "__main__":
    unittest.main()
