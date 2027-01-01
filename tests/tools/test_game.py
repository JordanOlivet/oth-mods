"""Unit tests of how tools/game.py puts the save back, with the game and the save made up. Windows only, as the tool."""
import argparse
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
HOLD_PROCESS = 43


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
        self.printed = io.StringIO()
        redirection = contextlib.redirect_stdout(self.printed)
        redirection.__enter__()
        self.addCleanup(redirection.__exit__, None, None, None)
        for name, value in {
            "save_backups": lambda: self.saves,
            "running": lambda: bool(self.processes),
            "game_process_ids": lambda: self.processes,
            "close": self.close,
            "hold_steam": self.hold_steam,
        }.items():
            patch = mock.patch.object(game, name, value)
            patch.start()
            self.addCleanup(patch.stop)
        self.hold_lasts = True
        patch = mock.patch.object(game.steam_hold, "holds", lambda process: self.hold_lasts and process == HOLD_PROCESS)
        patch.start()
        self.addCleanup(patch.stop)
        self.close_code = 0
        # For each hold: whether a run was pending, and the save.
        self.holds: list[tuple[bool, str]] = []
        self.steam_answers = True

    def hold_steam(self) -> int:
        if not self.steam_answers:
            raise OSError("no Steam")
        self.holds.append((self.saves.pending() is not None, self.saved()))
        return HOLD_PROCESS

    def close(self) -> int:
        self.processes = []
        return self.close_code

    def launch(self, process: int = GAME_PROCESS) -> None:
        self.saves.begin()
        self.saves.started(GAME_PROCESS, HOLD_PROCESS)
        self.processes = [process]
        self.profile.write_text("after", encoding="utf-8")

    def saved(self) -> str:
        return self.profile.read_text(encoding="utf-8")

    def test_stop_puts_the_save_back(self) -> None:
        self.launch()
        self.assertEqual(0, game.stop())
        self.assertEqual("before", self.saved())

    def test_steam_is_held_while_the_save_is_put_back(self) -> None:
        self.launch()
        game.stop()
        self.assertEqual([(True, "after")], self.holds)

    def test_a_hold_that_ended_during_the_run_is_said(self) -> None:
        self.launch()
        self.hold_lasts = False
        self.assertEqual(0, game.stop())
        self.assertIn(f"WARNING: the process that held Steam ({HOLD_PROCESS}) ended during the run", self.printed.getvalue())
        self.assertEqual([(True, "after")], self.holds)
        self.assertEqual("before", self.saved())

    def test_a_hold_that_lasted_is_not_warned_about(self) -> None:
        self.launch()
        game.stop()
        self.assertNotIn("WARNING", self.printed.getvalue())

    def test_a_run_begun_before_the_hold_was_noted_is_put_back(self) -> None:
        self.launch()
        self.saves.pending_file.write_text(f"{self.saves.pending().name}\n{GAME_PROCESS}\n", encoding="utf-8")
        self.assertEqual(0, game.stop())
        self.assertNotIn("WARNING", self.printed.getvalue())
        self.assertEqual("before", self.saved())

    def test_the_save_is_put_back_when_interrupted_at_the_hold(self) -> None:
        self.launch()
        with mock.patch.object(game, "hold_steam", side_effect=KeyboardInterrupt), self.assertRaises(KeyboardInterrupt):
            game.stop()
        self.assertEqual("before", self.saved())

    def test_steam_is_left_alone_when_no_game_started(self) -> None:
        self.saves.begin()
        game.put_save_back()
        self.assertIsNone(self.saves.pending())
        self.assertEqual([], self.holds)

    def test_the_save_is_put_back_without_steam(self) -> None:
        self.launch()
        self.steam_answers = False
        self.assertEqual(0, game.stop())
        self.assertEqual("before", self.saved())

    def test_steam_syncs_what_restore_and_keep_choose(self) -> None:
        for action, expected in (("restore", "before"), ("keep", "after")):
            self.profile.write_text("before", encoding="utf-8")
            self.holds.clear()
            self.launch()
            self.processes = []
            arguments = argparse.Namespace(action=action, files=[], timeout=1)
            self.assertEqual(0, game.act(arguments))
            self.assertEqual([(False, expected)], self.holds)

    def start_the_game(self, started: mock.Mock | None = None) -> tuple[int, list[str]]:
        """Runs game.start, whose game's process fails to start unless one is given; returns its code and its steps."""
        steps: list[str] = []

        def hold() -> int:
            self.assertIsNotNone(self.saves.pending())
            steps.append("hold")
            return self.hold_steam()

        def start(*_: object) -> mock.Mock:
            steps.append("game")
            if started is None:
                raise OSError("no game")
            return started

        folder = self.profile.parents[3] / "game"
        plugin = folder / "BepInEx" / "plugins" / "OTH.CoDriver.dll"
        plugin.parent.mkdir(parents=True)
        plugin.touch()
        with (mock.patch.object(game, "hold_steam", hold), mock.patch.object(game.game_desktop, "start", start),
              mock.patch.object(game, "game_folder", lambda: folder), mock.patch.object(game, "process_runs", lambda _: True),
              mock.patch.object(game.codriver, "run", return_value=0)):
            code, _ = game.start()
        return code, steps

    def test_steam_is_held_before_the_game_starts(self) -> None:
        self.assertEqual((2, ["hold", "game"]), self.start_the_game())

    def test_the_pending_run_names_its_game_and_its_hold(self) -> None:
        self.assertEqual((0, ["hold", "game"]), self.start_the_game(mock.Mock(process_id=GAME_PROCESS)))
        self.assertEqual((GAME_PROCESS, HOLD_PROCESS), (self.saves.process_id(), self.saves.hold_id()))

    def test_no_game_starts_when_steam_is_not_held(self) -> None:
        self.steam_answers = False
        self.assertEqual((2, ["hold"]), self.start_the_game())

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
