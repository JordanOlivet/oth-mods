"""Unit tests of what tools/game.py run does around the game: the expected log lines, the mods' settings and DLL
names, the exit codes. The game is made up. Windows only, as the tool."""
import contextlib
import io
import sys
import tempfile
import time
import unittest
import zipfile
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools"))

if sys.platform == "win32":
    import game

LOG = "[Info   :   BepInEx] Loading [OTH.CoDriver 0.1.0]\n[Info   :OTH.Cards] Card shows FRONT → live, 3 dash(es)\n"


@unittest.skipUnless(sys.platform == "win32", "game.py starts a Windows game")
class GameRunTest(unittest.TestCase):
    def setUp(self) -> None:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        base = Path(temporary.name)
        self.folder = base / "game"
        self.backups = base / "settings-backups"
        self.config = self.folder / "BepInEx" / "config" / "a.cfg"
        self.plugin = self.folder / "BepInEx" / "plugins" / "X.dll"
        self.write(self.config, "before")
        self.write(self.plugin, "")
        self.printed = io.StringIO()
        redirection = contextlib.redirect_stdout(self.printed)
        redirection.__enter__()
        self.addCleanup(redirection.__exit__, None, None, None)
        self.game_runs = False
        self.replace(game_folder=lambda: self.folder, running=lambda: self.game_runs, SETTINGS_BACKUP_FOLDER=self.backups,
                     TOOL_DATA=base, LOCK_FILE=base / "game.lock")

    def replace(self, **values: object) -> None:
        for name, value in values.items():
            patch = mock.patch.object(game, name, value)
            patch.start()
            self.addCleanup(patch.stop)

    def write(self, path: Path, text: str) -> None:
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text, encoding="utf-8")


class ExpectedLogTest(GameRunTest):
    def test_the_expected_lines_are_read_from_the_comments(self) -> None:
        lines = ["# expect-log: Card shows .+ live", "  #expect-log:  \\d+ dash\\(es\\)  ", "# a comment", "state",
                 "ui expect-log: no", "# expect-log:", "# see expect-log: no"]
        self.assertEqual(["Card shows .+ live", "\\d+ dash\\(es\\)"], game.expected_log_lines(lines))

    def test_every_expected_line_is_in_the_log(self) -> None:
        self.write(self.folder / "BepInEx" / "LogOutput.log", LOG)
        self.assertEqual(0, game.check_log([r"FRONT → live, \d dash\(es\)$", r"Loading \[OTH"]))
        self.assertIn("game: log has: [Info   :OTH.Cards] Card shows FRONT", self.printed.getvalue())

    def test_each_missing_line_is_named(self) -> None:
        self.write(self.folder / "BepInEx" / "LogOutput.log", LOG)
        # The last one spans two lines: a pattern matches within one.
        self.assertEqual(1, game.check_log(["No such line", r"Loading \[OTH", r"0\.1\.0\]\s+\[Info"]))
        missing = [line for line in self.printed.getvalue().splitlines() if "not found" in line]
        self.assertEqual(["game: expected log line not found: No such line",
                          r"game: expected log line not found: 0\.1\.0\]\s+\[Info"], missing)

    def test_a_log_that_is_not_all_utf8_is_read(self) -> None:
        log = self.folder / "BepInEx" / "LogOutput.log"
        log.write_bytes(b"caf\xe9\nCard shows\n")
        self.assertEqual(0, game.check_log(["Card shows"]))


class SettingsTest(GameRunTest):
    def test_the_settings_changed_since_are_put_back(self) -> None:
        nested, preferences = self.config.parent / "sub" / "b.txt", self.folder / "UserData" / "MelonPreferences.cfg"
        for path in (nested, preferences):
            self.write(path, "before")
        self.write(self.folder / "UserData" / "other.txt", "before")
        backup = game.backup_settings()
        with zipfile.ZipFile(backup) as archive:
            self.assertEqual({"BepInEx/config/a.cfg", "BepInEx/config/sub/b.txt", "UserData/MelonPreferences.cfg"},
                             set(archive.namelist()))
        self.write(self.config, "after")
        preferences.unlink()
        made = self.config.with_name("made.cfg")
        self.write(made, "after")
        game.restore_settings(backup)
        self.assertEqual(["before"] * 3, [path.read_text(encoding="utf-8") for path in (self.config, nested, preferences)])
        self.assertTrue(made.exists())
        self.assertIn("put back: BepInEx/config/a.cfg, UserData/MelonPreferences.cfg\n", self.printed.getvalue())

    def test_a_setting_comes_back_with_its_folder(self) -> None:
        nested = self.config.parent / "sub" / "b.txt"
        self.write(nested, "before")
        backup = game.backup_settings()
        nested.unlink()
        nested.parent.rmdir()
        game.restore_settings(backup)
        self.assertEqual("before", nested.read_text(encoding="utf-8"))

    def test_a_setting_that_cannot_be_written_does_not_keep_the_others(self) -> None:
        other = self.config.with_name("b.cfg")
        self.write(other, "before")
        backup = game.backup_settings()
        for path in (self.config, other):
            self.write(path, "after")
        self.config.chmod(0o444)
        with self.assertRaises(OSError) as raised:
            game.restore_settings(backup)
        self.assertEqual("before", other.read_text(encoding="utf-8"))
        self.assertIn("BepInEx/config/a.cfg", str(raised.exception))
        self.assertIn(str(backup), str(raised.exception))

    def test_only_the_newest_backups_are_kept(self) -> None:
        names = [f"20261231-1200{second:02}.zip" for second in range(game.SETTINGS_BACKUPS_KEPT + 2)]
        for name in names:
            self.write(self.backups / name, "")
        # A folder lists its files in no promised order.
        with mock.patch.object(Path, "glob", lambda folder, _: [folder / name for name in reversed(names)]):
            game.prune_settings()
        self.assertEqual(names[2:], sorted(path.name for path in self.backups.iterdir()))

    def test_a_backup_removes_the_ones_too_old(self) -> None:
        for second in range(game.SETTINGS_BACKUPS_KEPT):
            self.write(self.backups / f"20200101-1200{second:02}.zip", "")
        backup = game.backup_settings()
        self.assertTrue(backup.exists())
        self.assertFalse((self.backups / "20200101-120000.zip").exists())
        self.assertEqual(game.SETTINGS_BACKUPS_KEPT, len(list(self.backups.iterdir())))

    def test_few_backups_are_all_kept(self) -> None:
        self.write(self.backups / "20261231-120000.zip", "")
        game.prune_settings()
        self.assertEqual(1, len(list(self.backups.iterdir())))


class ModNamesTest(GameRunTest):
    def test_the_mods_turned_on_or_off_get_their_names_back(self) -> None:
        off = self.folder / "Mods" / "Y.dll_disabled"
        self.write(off, "")
        self.write(self.plugin.with_name("X.dll.bak"), "")
        before = game.mod_files()
        self.assertEqual({self.plugin, off}, before)
        self.plugin.rename(self.plugin.with_name("X.dll_disabled"))
        off.rename(off.with_name("Y.dll"))
        self.assertTrue(game.restore_mod_names(before))
        self.assertEqual(before, game.mod_files())

    def test_a_mod_that_is_gone_or_new_is_reported(self) -> None:
        before = game.mod_files()
        self.plugin.unlink()
        self.assertFalse(game.restore_mod_names(before))
        self.write(self.plugin, "")
        self.write(self.plugin.with_name("New.dll"), "")
        self.assertFalse(game.restore_mod_names(before))
        self.assertIn("New.dll", self.printed.getvalue())


class RunTest(GameRunTest):
    def run_files(self, *codes: int) -> tuple[int, list[str]]:
        """Runs one file per code, each changing a setting and a mod's name; returns run's code and the files played."""
        played: list[str] = []
        left = iter(codes)

        def play(file: Path, *_: object) -> int:
            played.append(file.name)
            self.write(self.config, "after")
            if self.plugin.exists():
                self.plugin.rename(game.other_name(self.plugin))
            return next(left)

        self.replace(play=play)
        return game.run([Path(f"{number}.cmd") for number in range(len(codes))], 1), played

    def assert_put_back(self) -> None:
        self.assertEqual("before", self.config.read_text(encoding="utf-8"))
        self.assertTrue(self.plugin.exists())

    def test_files_that_pass_are_all_played(self) -> None:
        self.assertEqual((0, ["0.cmd", "1.cmd"]), self.run_files(0, 0))
        self.assert_put_back()

    def test_the_first_failure_ends_the_run(self) -> None:
        self.assertEqual((2, ["0.cmd", "1.cmd"]), self.run_files(0, 2, 0))
        self.assert_put_back()

    def test_the_timeout_and_the_games_arguments_reach_the_game(self) -> None:
        file = self.folder / "a.cmd"
        self.write(file, "# FRONT →\nstate\n")
        borrowed = mock.Mock(return_value=0)
        self.replace(play_on_borrowed_save=borrowed, put_save_back=lambda: None)
        self.assertEqual(0, game.run([file], 7, "-benchmark"))
        borrowed.assert_called_once_with(file, ["# FRONT →", "state"], 7, "-benchmark")

    def test_an_interrupted_run_puts_the_mods_back(self) -> None:
        def play(*_: object) -> int:
            self.write(self.config, "after")
            raise KeyboardInterrupt

        self.replace(play=play)
        with self.assertRaises(KeyboardInterrupt):
            game.run([Path("0.cmd")], 1)
        self.assert_put_back()

    def test_the_mods_get_their_names_back_when_their_settings_do_not(self) -> None:
        self.replace(restore_settings=mock.Mock(side_effect=PermissionError("locked")))
        with self.assertRaises(PermissionError):
            self.run_files(0)
        self.assertTrue(self.plugin.exists())

    def test_nothing_is_put_back_under_a_running_game(self) -> None:
        self.game_runs = True
        code, _ = self.run_files(0)
        self.assertEqual(1, code)
        self.assertEqual("after", self.config.read_text(encoding="utf-8"))
        self.assertFalse(self.plugin.exists())

    def test_mods_that_still_differ_fail_a_run_that_passed(self) -> None:
        self.replace(play=lambda *_: self.plugin.unlink() or 0)
        self.assertEqual(1, game.run([Path("0.cmd")], 1))


class PlayTest(GameRunTest):
    def setUp(self) -> None:
        super().setUp()
        self.steps: list[str] = []
        self.sent = self.closed = 0
        self.process = mock.Mock()
        self.start = mock.Mock(return_value=(0, self.process))
        self.replace(start=self.start, close=self.close, report_windows=lambda: self.steps.append("windows"),
                     kill=lambda: self.steps.append("kill"))
        patch = mock.patch.object(game.codriver, "run", side_effect=lambda *_, **__: self.sent)
        self.send = patch.start()
        self.addCleanup(patch.stop)

    def close(self) -> int:
        # The game writes the last lines of its log as it closes.
        self.steps.append("close")
        self.write(self.folder / "BepInEx" / "LogOutput.log", LOG)
        return self.closed

    def play(self, *lines: str) -> int:
        return game.play_on_borrowed_save(Path("a.cmd"), list(lines), 7, "-benchmark")

    def test_a_run_passes_when_all_went_well(self) -> None:
        self.assertEqual(0, self.play("# expect-log: Card shows", "state"))
        self.assertEqual(["windows", "close"], self.steps)
        self.assertIn("run of a.cmd passed", self.printed.getvalue())

    def test_the_file_is_sent_to_the_game_started(self) -> None:
        self.play("# a comment", "state")
        self.start.assert_called_once_with("-benchmark")
        self.send.assert_called_once_with(
            self.folder / "BepInEx" / "codriver", ["# a comment", "state"], 7, alive=self.process.alive)

    def test_a_run_fails_on_any_of_its_three_verdicts(self) -> None:
        for sent, closed, expected in ((2, 0, "Card shows"), (0, 1, "Card shows"), (0, 0, "No such line")):
            with self.subTest(sent=sent, closed=closed, expected=expected):
                self.sent, self.closed = sent, closed
                self.assertEqual(1, self.play(f"# expect-log: {expected}", "state"))
        self.assertEqual(["windows", "close"] * 3, self.steps)

    def test_a_game_that_did_not_start_gives_its_code(self) -> None:
        self.replace(start=lambda _: (2, None))
        self.assertEqual(2, self.play("state"))
        self.assertEqual([], self.steps)

    def test_an_interrupted_file_kills_the_game(self) -> None:
        with mock.patch.object(game.codriver, "run", side_effect=KeyboardInterrupt), self.assertRaises(KeyboardInterrupt):
            self.play("state")
        self.assertEqual(["kill"], self.steps)


class AloneTest(GameRunTest):
    def test_a_second_tool_does_not_work_beside_the_first(self) -> None:
        began = time.monotonic()
        self.assertEqual(2, game.alone(lambda: game.alone(lambda: self.fail("both work"))))
        # The lock that waits for its turn tries for ten seconds.
        self.assertLess(time.monotonic() - began, 5)

    def test_the_next_tool_works_once_the_first_ended(self) -> None:
        self.assertEqual([0, 1], [game.alone(lambda: 0), game.alone(lambda: 1)])


if __name__ == "__main__":
    unittest.main()
