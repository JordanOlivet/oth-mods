"""Unit tests of tools/save_backup.py, on a save made up in a temporary folder."""
import contextlib
import io
import shutil
import sys
import tempfile
import unittest
import zipfile
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools"))

import save_backup
from save_backup import SaveBackups

PROFILE = "1234/Saves/Player1.json"


class SaveBackupsTest(unittest.TestCase):
    def setUp(self) -> None:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        base = Path(temporary.name)
        self.second = base / "second"
        self.save = SaveBackups(base / "save", base / "backups", self.second)
        self.write(PROFILE, "before")
        self.write("1234/Saves/FogOfWar/Valley.fow", "fog")
        self.write("1234/Settings/settings", "volume")
        self.write("1234/Screenshots/a.png", "picture")
        self.output = io.StringIO()
        redirection = contextlib.redirect_stdout(self.output)
        redirection.__enter__()
        self.addCleanup(redirection.__exit__, None, None, None)
        clock = iter(f"20260101-{second:06d}" for second in range(1000))
        patch = mock.patch.object(save_backup.time, "strftime", lambda _: next(clock))
        patch.start()
        self.addCleanup(patch.stop)

    def write(self, name: str, text: str) -> None:
        path = self.save.root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text, encoding="utf-8")

    def read(self, name: str) -> str:
        return (self.save.root / name).read_text(encoding="utf-8")

    def names(self, folder: Path) -> list[str]:
        return [path.name for path in self.save.zips(folder)]

    def test_a_run_leaves_the_save_as_it_was(self) -> None:
        self.save.begin()
        self.write(PROFILE, "after")
        self.write("1234/Saves/Animals/new.png", "new")
        (self.save.root / "1234/Saves/FogOfWar/Valley.fow").unlink()
        self.save.end()
        self.assertEqual("before", self.read(PROFILE))
        self.assertEqual("fog", self.read("1234/Saves/FogOfWar/Valley.fow"))
        self.assertFalse((self.save.root / "1234/Saves/Animals/new.png").exists())
        self.assertIsNone(self.save.pending())

    def test_screenshots_are_left_alone(self) -> None:
        self.save.begin()
        self.write("1234/Screenshots/b.png", "taken during the run")
        self.save.end()
        self.assertEqual("taken during the run", self.read("1234/Screenshots/b.png"))

    def test_an_unchanged_save_is_not_backed_up_twice(self) -> None:
        self.assertEqual(self.save.back_up(), self.save.back_up())
        self.write(PROFILE, "played")
        self.save.back_up()
        self.assertEqual(2, len(self.names(self.save.folder)))

    def test_an_unreadable_newest_backup_is_replaced(self) -> None:
        broken = self.save.back_up()
        content = bytearray(broken.read_bytes())
        content[len(content) // 4] ^= 0xFF
        broken.write_bytes(content[: len(content) // 2])
        good = self.save.back_up()
        self.assertNotEqual(broken, good)
        self.assertEqual([], self.save.differences(good))

    def test_a_backup_that_does_not_match_the_save_is_refused(self) -> None:
        with mock.patch.object(self.save, "differences", return_value=[PROFILE]), self.assertRaises(SystemExit):
            self.save.begin()
        self.assertEqual([], self.names(self.save.folder))
        self.assertIsNone(self.save.pending())

    def test_the_newest_backups_are_kept_and_the_pending_one(self) -> None:
        self.save.begin()
        pending = self.save.pending()
        for number in range(save_backup.BACKUPS_KEPT + 2):
            self.write(PROFILE, str(number))
            self.save.back_up()
        for folder in (self.save.folder, self.second):
            names = self.names(folder)
            self.assertEqual(save_backup.BACKUPS_KEPT + 1, len(names))
            self.assertIn(pending.name, names)

    def test_the_second_folder_holds_the_same_backup(self) -> None:
        backup = self.save.back_up()
        self.assertEqual(backup.read_bytes(), (self.second / backup.name).read_bytes())
        (self.second / backup.name).write_bytes(b"damaged")
        self.save.back_up()
        self.assertEqual(backup.read_bytes(), (self.second / backup.name).read_bytes())

    def test_a_missing_second_disk_warns_and_stops_nothing(self) -> None:
        # A file where the folder should be: mkdir fails, as on an absent drive.
        self.second.write_text("not a folder", encoding="utf-8")
        self.assertTrue(self.save.back_up().is_file())
        self.assertIn("WARNING: no second copy", self.output.getvalue())

    def test_a_cut_run_blocks_until_the_player_chooses(self) -> None:
        self.save.begin()
        self.write(PROFILE, "played since")
        self.assertTrue(self.save.left_by_cut_run())
        self.assertEqual("played since", self.read(PROFILE))
        self.assertEqual(0, self.save.keep())
        self.assertEqual("played since", self.read(PROFILE))
        self.assertFalse(self.save.left_by_cut_run())

    def test_a_cut_run_that_changed_nothing_does_not_block(self) -> None:
        self.save.begin()
        self.assertFalse(self.save.left_by_cut_run())
        self.assertIsNone(self.save.pending())

    def test_restore_puts_back_the_cut_run_and_keeps_what_it_replaces(self) -> None:
        self.save.begin()
        self.write(PROFILE, "played since")
        self.assertEqual(0, self.save.restore(None))
        self.assertEqual("before", self.read(PROFILE))
        self.assertIsNone(self.save.pending())
        self.save.restore(self.save.zips(self.save.folder)[-1])
        self.assertEqual("played since", self.read(PROFILE))

    def test_restore_of_the_oldest_backup_survives_the_rotation(self) -> None:
        for number in range(save_backup.BACKUPS_KEPT + 1):
            self.write(PROFILE, str(number))
            self.save.back_up()
        oldest = self.save.zips(self.save.folder)[0]
        self.write(PROFILE, "now")
        self.assertEqual(0, self.save.restore(oldest))
        self.assertEqual("1", self.read(PROFILE))

    def test_a_backup_made_with_the_clock_set_back_is_kept(self) -> None:
        for folder in (self.save.folder, self.second):
            folder.mkdir()
            for number in range(save_backup.BACKUPS_KEPT):
                (folder / f"20300101-{number:06d}.zip").write_bytes(b"")
        self.save.begin()
        self.assertTrue(self.save.pending().is_file())
        self.assertTrue((self.second / self.save.pending().name).is_file())

    def test_runs_do_not_push_out_the_history(self) -> None:
        for number in range(save_backup.REPLACED_KEPT + 2):
            self.save.begin()
            self.write(PROFILE, f"run {number}")
            self.save.end()
        self.assertEqual(1, len(self.names(self.save.folder)))
        self.assertEqual(save_backup.REPLACED_KEPT, len(self.names(self.save.folder / save_backup.REPLACED_FOLDER)))

    def test_what_a_run_left_can_be_put_back(self) -> None:
        self.save.begin()
        self.write(PROFILE, "run")
        self.save.end()
        self.save.restore(self.save.zips(self.save.folder / save_backup.REPLACED_FOLDER)[-1])
        self.assertEqual("run", self.read(PROFILE))

    def test_a_second_run_does_not_forget_the_pending_one(self) -> None:
        self.save.begin()
        pending = self.save.pending()
        self.write(PROFILE, "after")
        with self.assertRaises(SystemExit):
            self.save.begin()
        self.assertEqual(pending, self.save.pending())

    def test_a_folder_a_run_made_goes(self) -> None:
        self.save.begin()
        self.write("1234/LocalLiveries/made", "by the run")
        self.save.end()
        self.assertFalse((self.save.root / "1234/LocalLiveries/made").exists())

    def test_restore_of_a_cut_run_removes_a_folder_it_made(self) -> None:
        self.save.begin()
        self.write("1234/LocalLiveries/made", "by the run")
        self.assertEqual(0, self.save.restore(None))
        self.assertFalse((self.save.root / "1234/LocalLiveries/made").exists())

    def test_a_name_changed_by_its_case_is_put_back(self) -> None:
        self.save.begin()
        path = self.save.root / PROFILE
        path.rename(path.with_name("PLAYER1.json"))
        self.save.end()
        self.assertEqual("before", self.read(PROFILE))
        self.assertIn("Player1.json", [path.name for path in path.parent.iterdir()])

    def test_end_without_a_run_says_so(self) -> None:
        with self.assertRaises(SystemExit):
            self.save.end()

    def test_the_processes_of_the_run_are_remembered(self) -> None:
        self.save.begin()
        self.assertIsNone(self.save.process_id())
        self.assertIsNone(self.save.hold_id())
        self.save.started(42, 43)
        self.assertEqual(42, self.save.process_id())
        self.assertEqual(43, self.save.hold_id())
        self.assertTrue(self.save.pending().is_file())

    def test_restore_refuses_what_is_not_a_save(self) -> None:
        contents = {"settings.zip": "BepInEx/config/a.cfg", "climb.zip": "1234/Saves/../../../a", "empty.zip": None}
        for name, entry in contents.items():
            path = self.save.root.parent / name
            with zipfile.ZipFile(path, "w") as archive:
                if entry:
                    archive.writestr(entry, "x")
            with self.subTest(name):
                self.assertEqual(2, self.save.restore(path))
                self.assertEqual("before", self.read(PROFILE))
        self.assertEqual(2, self.save.restore(Path("missing.zip")))

    def test_restore_refuses_a_damaged_backup(self) -> None:
        backup = self.save.back_up()
        content = bytearray(backup.read_bytes())
        # Inside the first file's data: the list of files at the end still reads.
        content[45] ^= 0xFF
        backup.write_bytes(content)
        self.assertEqual(2, self.save.restore(backup))
        self.assertEqual("before", self.read(PROFILE))

    def test_restore_brings_back_a_lost_save_by_its_name(self) -> None:
        backup = self.save.back_up()
        shutil.rmtree(self.save.root)
        self.assertEqual(0, self.save.restore(Path(backup.name)))
        self.assertEqual("before", self.read(PROFILE))

    def test_restore_leaves_alone_what_the_backup_does_not_hold(self) -> None:
        backup = self.save.back_up()
        self.write("5678/Saves/Player1.json", "another account")
        self.write("1234/LocalLiveries/mine", "livery")
        self.assertEqual(0, self.save.restore(backup))
        self.assertEqual("another account", self.read("5678/Saves/Player1.json"))
        self.assertEqual("livery", self.read("1234/LocalLiveries/mine"))

    def test_restore_without_a_cut_run_needs_a_name(self) -> None:
        self.assertEqual(2, self.save.restore(None))

    def test_a_save_that_cannot_be_put_back_stays_pending(self) -> None:
        self.save.begin()
        self.write(PROFILE, "after")
        with mock.patch.object(save_backup.os, "replace", side_effect=PermissionError), self.assertRaises(PermissionError):
            self.save.end()
        self.assertIsNotNone(self.save.pending())


if __name__ == "__main__":
    unittest.main()
