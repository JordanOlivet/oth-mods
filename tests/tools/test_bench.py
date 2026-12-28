"""Unit tests of what tools/bench.py computes, without the game. Windows only, as the tool."""
import sys
import tempfile
import unittest
from datetime import datetime
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools"))

if sys.platform == "win32":
    import bench

PREFERENCES = "[PerfFix]\r\n# Enabled = nothing\r\nSwap = true\r\n\r\n[Visual]\r\nEnabled = true\r\nLod = 1.5\r\n[Other]\r\nEnabled = true\r\n"


@unittest.skipUnless(sys.platform == "win32", "bench.py starts a Windows game")
class BenchTest(unittest.TestCase):
    def test_the_lows_are_the_mean_of_the_slowest_frames(self) -> None:
        times = [8.0] * 990 + [20.0] * 9 + [100.0]
        self.assertAlmostEqual(bench.slowest_rate(times, 0.01), 1000 / 28)
        self.assertAlmostEqual(bench.slowest_rate(times, 0.001), 10)
        self.assertAlmostEqual(bench.slowest_rate(times, 0.0001), 10)

    def test_the_average_rate_counts_time_not_frames(self) -> None:
        self.assertAlmostEqual(bench.average_rate([10.0, 30.0]), 50)

    def test_a_preference_is_set_in_its_section_only(self) -> None:
        changed = bench.set_preference(PREFERENCES, "Visual", "Enabled", "false")
        self.assertEqual(changed, PREFERENCES.replace("Enabled = true\r\nLod", "Enabled = false\r\nLod"))

    def test_a_preference_that_is_not_there_is_an_error(self) -> None:
        with self.assertRaises(ValueError):
            bench.set_preference(PREFERENCES, "PerfFix", "Lod", "1")

    def test_a_variant_reads_its_changes(self) -> None:
        self.assertEqual(bench.parse_variant("a=off:X.dll,Visual.Lod=2"), ("a", [("off", "X.dll"), ("set", "Visual", "Lod", "2")]))
        self.assertEqual(bench.parse_variant("b=game:VolumetricLight=2"), ("b", [("game", "VolumetricLight", "2")]))
        self.assertEqual(bench.parse_variant("tuned="), ("tuned", []))
        for wrong in ("tuned", "a b=", "a=Lod=2"):
            with self.assertRaises(ValueError):
                bench.parse_variant(wrong)

    def test_a_mod_is_turned_off_wherever_it_is_installed(self) -> None:
        with tempfile.TemporaryDirectory() as folder, mock.patch.object(bench.game, "game_folder", lambda: Path(folder)):
            plugin = Path(folder) / "BepInEx" / "plugins" / "X.dll"
            plugin.parent.mkdir(parents=True)
            plugin.touch()
            bench.apply([("off", "X.dll")])
            self.assertEqual([path.name for path in plugin.parent.iterdir()], ["X.dll_disabled"])
            with self.assertRaises(ValueError):
                bench.check([("off", "X.dll")])

    def test_the_mods_come_back_from_the_disk_after_a_cut(self) -> None:
        with tempfile.TemporaryDirectory() as name:
            folder = Path(name)
            plugin, preferences = folder / "Mods" / "X.dll", folder / bench.PREFERENCES
            for path in (plugin, preferences):
                path.parent.mkdir(parents=True)
            plugin.touch()
            preferences.write_bytes(PREFERENCES.encode())
            with mock.patch.object(bench.game, "game_folder", lambda: folder), \
                    mock.patch.object(bench, "KEPT_MODS", folder / "kept"), \
                    mock.patch.object(bench.game, "running", lambda: True):
                bench.keep_mods()
                bench.apply([("off", "X.dll"), ("set", "Visual", "Lod", "2")])
                self.assertFalse(bench.put_mods_back())
                self.assertFalse(plugin.exists())
                with mock.patch.object(bench.game, "running", lambda: False):
                    self.assertTrue(bench.put_mods_back())
                self.assertTrue(plugin.exists())
                self.assertEqual(preferences.read_bytes(), PREFERENCES.encode())
                self.assertFalse(bench.KEPT_MODS.exists())

    def test_the_power_is_read_between_the_two_times_only(self) -> None:
        log = "\n".join(f"2026/12/28 20:42:0{second}.500, {100 + second}.25, 50" for second in range(5)) + "\n2026/12/28 20:4"
        start = datetime(2026, 12, 28, 20, 42, 1).timestamp()
        self.assertEqual(bench.power_between(log, start, start + 2), [(101.25, 50), (102.25, 50)])

    def test_every_variant_takes_each_place(self) -> None:
        self.assertEqual(bench.rounds_of(["a", "b", "c"], 4), [["a", "b", "c"], ["b", "c", "a"], ["c", "a", "b"], ["a", "b", "c"]])

    def test_the_report_pools_the_frames_of_a_variant(self) -> None:
        runs = [{"flyby": 1, "variant": "a", "watts": watts, "load": 50, "times": times}
                for watts, times in ((100, [10.0]), (110, [30.0]))]
        line = bench.report(runs, lambda run: run["times"]).splitlines()[-1]
        self.assertEqual(line, "| 1 | a | 2 | 2 | 105.0 (100, 110) | 50 % | 50.0 | 33.3 | 33.3 | 33.3 |")
