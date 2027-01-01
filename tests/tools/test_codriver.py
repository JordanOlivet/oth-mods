"""Unit tests of how tools/codriver.py sends commands and reads their replies, with the game and the clock made up."""
import contextlib
import io
import itertools
import json
import os
import sys
import tempfile
import unittest
from collections.abc import Callable
from pathlib import Path
from unittest import mock

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools"))

import codriver

STAMP = "20261231-120000"
SENT = f"{STAMP}-{os.getpid()}.cmd"
# More looks at the clock than any test needs: a run that never ends fails instead of hanging the check.
MOST_LOOKS = 1000


def line_of(file: str = SENT, **fields: object) -> bytes:
    return json.dumps({"file": file, "ok": True, **fields}, ensure_ascii=False).encode() + b"\n"


class FakeTime:
    """The clock codriver reads: a sleep moves it on, and lets the game take its next step."""

    def __init__(self, steps: list[Callable[[], object]]) -> None:
        self.steps = steps
        self.seconds = 0.0
        self.polls = 0
        self.looks = 0

    def monotonic(self) -> float:
        self.looks += 1
        if self.looks > MOST_LOOKS:
            raise AssertionError("codriver still waits")
        return self.seconds

    def strftime(self, _: str) -> str:
        return STAMP

    def sleep(self, seconds: float) -> None:
        self.seconds += seconds
        self.polls += 1
        if self.steps:
            self.steps.pop(0)()


class CodriverTest(unittest.TestCase):
    def setUp(self) -> None:
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.folder = Path(temporary.name)
        self.inbox = self.folder / "inbox"
        self.inbox.mkdir()
        self.outbox = self.folder / "outbox.jsonl"

    def append(self, data: bytes) -> None:
        with self.outbox.open("ab") as stream:
            stream.write(data)

    def take(self) -> None:
        (self.inbox / SENT).unlink()

    def run_with(self, lines: list[str], *steps: Callable[[], object], timeout: float = 20, **options: object) -> tuple[int, str]:
        """Runs codriver.run while the game takes one step per poll; returns the exit code and what was printed."""
        self.clock = FakeTime(list(steps))
        printed = io.StringIO()
        with mock.patch.object(codriver, "time", self.clock), contextlib.redirect_stdout(printed):
            code = codriver.run(self.folder, lines, timeout, **options)
        return code, printed.getvalue()


class SendTest(CodriverTest):
    def test_blank_lines_and_comments_are_not_commands(self) -> None:
        self.assertEqual(2, codriver.commands_of(["# a comment", "", "   ", "state", "  # indented", "  ui Canvas #1"]))

    def test_the_file_appears_whole_under_its_final_name(self) -> None:
        renamed: list[tuple[str, str]] = []
        replace = Path.replace

        def watched(source: Path, target: Path) -> Path:
            renamed.append((source.suffix, source.read_text(encoding="utf-8")))
            return replace(source, target)

        with mock.patch.object(Path, "replace", watched):
            final = codriver.send(self.folder, "a", ["ui FRONT →", "state"])
        self.assertEqual([(".part", "ui FRONT →\nstate\n")], renamed)
        self.assertEqual([final], list(self.inbox.iterdir()))
        self.assertEqual(self.inbox / "a.cmd", final)

    def test_no_inbox_ends_the_tool(self) -> None:
        self.inbox.rmdir()
        with self.assertRaisesRegex(SystemExit, "no inbox"):
            codriver.send(self.folder, "a", ["state"])


class RepliesTest(CodriverTest):
    def read(self, start: int, *chunks: bytes) -> list[list[dict]]:
        """The replies to a.cmd that each chunk completes."""
        reader = codriver.replies(self.outbox, start, "a.cmd")
        found = []
        for chunk in chunks:
            self.append(chunk)
            # The reader yields None once it has read all there is.
            found.append(list(itertools.takewhile(lambda reply: reply is not None, reader)))
        return found

    def test_an_outbox_not_written_yet_has_no_reply(self) -> None:
        self.assertIsNone(next(codriver.replies(self.outbox, 0, "a.cmd")))

    def test_a_reply_is_read_once_its_line_is_whole(self) -> None:
        whole = line_of("a.cmd", text="FRONT →")
        # Cut inside the arrow, which takes three bytes.
        cut = whole.index("→".encode()) + 1
        found = self.read(0, whole[:cut], whole[cut:-1], whole[-1:])
        self.assertEqual([[], [], [{"file": "a.cmd", "ok": True, "text": "FRONT →"}]], found)

    def test_each_reply_is_read_once_and_in_order(self) -> None:
        found = self.read(0, line_of("a.cmd", line=1) + line_of("a.cmd", line=2), line_of("a.cmd", line=3))
        self.assertEqual([[1, 2], [3]], [[reply["line"] for reply in replies] for replies in found])

    def test_the_replies_to_another_file_are_passed_over(self) -> None:
        found = self.read(0, line_of("b.cmd", line=1) + line_of("a.cmd", line=2) + b'{"ok": true}\n')
        self.assertEqual([[2]], [[reply["line"] for reply in replies] for replies in found])

    def test_what_the_outbox_held_before_is_passed_over(self) -> None:
        self.append(line_of("a.cmd", line=1))
        found = self.read(self.outbox.stat().st_size, line_of("a.cmd", line=2))
        self.assertEqual([[2]], [[reply["line"] for reply in replies] for replies in found])


class RunTest(CodriverTest):
    def test_every_command_answered_ok(self) -> None:
        code, printed = self.run_with(
            ["# a comment", "state", "ui Canvas"], self.take,
            lambda: self.append(line_of(line=2, text="FRONT →")), lambda: self.append(line_of(line=3)))
        self.assertEqual(0, code)
        *printed_replies, summary = printed.splitlines()
        self.assertEqual([2, 3], [json.loads(reply)["line"] for reply in printed_replies])
        self.assertIn("FRONT →", printed)
        self.assertEqual("codriver: 2 replies, 0 failed, 0 not run", summary)

    def test_a_failed_command_and_the_ones_it_skips(self) -> None:
        code, printed = self.run_with(
            ["state", "click Nothing", "quit"], self.take,
            lambda: self.append(line_of() + line_of(ok=False) + line_of(ok=False, skipped=True)))
        self.assertEqual(1, code)
        self.assertIn("codriver: 3 replies, 1 failed, 1 not run", printed)

    def test_a_reply_without_its_verdict_is_a_failure(self) -> None:
        code, _ = self.run_with(["state"], self.take, lambda: self.append(b'{"file": "%s"}\n' % SENT.encode()))
        self.assertEqual(1, code)

    def test_an_old_reply_of_the_same_name_is_no_answer(self) -> None:
        self.append(line_of())
        code, printed = self.run_with(["state"], self.take, timeout=5)
        self.assertEqual(1, code)
        self.assertIn("timed out after 5 s, 0 of 1 replies", printed)

    def test_nothing_is_sent_without_a_command(self) -> None:
        code, printed = self.run_with(["# a comment", ""])
        self.assertEqual(0, code)
        self.assertIn("no command to send", printed)
        self.assertEqual([], list(self.inbox.iterdir()))

    def test_a_file_never_taken_is_withdrawn(self) -> None:
        code, printed = self.run_with(["state"], take_deadline=3)
        self.assertEqual(2, code)
        self.assertIn(f"{SENT} not taken after 3 s", printed)
        self.assertEqual([], list(self.inbox.iterdir()))
        self.assertAlmostEqual(3, self.clock.seconds, delta=2 * codriver.POLL_SECONDS)

    def test_a_file_never_taken_is_withdrawn_at_a_shorter_timeout(self) -> None:
        code, printed = self.run_with(["quit"], timeout=2, take_deadline=10)
        self.assertEqual(2, code)
        self.assertIn(f"{SENT} not taken after 2 s", printed)
        self.assertEqual([], list(self.inbox.iterdir()))

    def withdraw_with(self, meanwhile: Callable[[], object], **options: object) -> tuple[int, str]:
        """Runs one command nobody takes, with `meanwhile` played each time codriver is about to withdraw its file."""
        unlink = Path.unlink

        def watched(path: Path, *arguments: object, **named: object) -> None:
            meanwhile()
            unlink(path, *arguments, **named)

        with mock.patch.object(Path, "unlink", watched):
            return self.run_with(["state"], **options)

    def test_a_file_taken_as_it_is_withdrawn_is_waited_for(self) -> None:
        def take_and_answer() -> None:
            if (self.inbox / SENT).exists():
                os.remove(self.inbox / SENT)
                self.append(line_of())

        code, _ = self.withdraw_with(take_and_answer, take_deadline=3)
        self.assertEqual(0, code)

    def test_a_file_the_game_holds_open_is_withdrawn_at_the_next_poll(self) -> None:
        held = [PermissionError("held open")]

        def hold_once() -> None:
            if held:
                raise held.pop()

        code, printed = self.withdraw_with(hold_once, take_deadline=3)
        self.assertEqual(2, code)
        self.assertIn(f"{SENT} not taken after 3 s", printed)
        self.assertEqual([], list(self.inbox.iterdir()))

    def test_a_file_that_cannot_be_withdrawn_is_named(self) -> None:
        code, printed = self.withdraw_with(mock.Mock(side_effect=PermissionError("held open")), timeout=5, take_deadline=3)
        self.assertEqual(1, code)
        self.assertIn(f"WARNING: {self.inbox / SENT} could not be withdrawn", printed)

    def test_an_interruption_withdraws_the_file(self) -> None:
        with self.assertRaises(KeyboardInterrupt):
            self.run_with(["state"], mock.Mock(side_effect=KeyboardInterrupt))
        self.assertEqual([], list(self.inbox.iterdir()))

    def test_a_file_taken_has_the_whole_timeout(self) -> None:
        code, printed = self.run_with(["state", "wait seconds 60"], self.take, lambda: self.append(line_of()), timeout=8, take_deadline=3)
        self.assertEqual(1, code)
        self.assertIn("timed out after 8 s, 1 of 2 replies", printed)
        self.assertAlmostEqual(8, self.clock.seconds, delta=2 * codriver.POLL_SECONDS)

    def test_a_file_taken_may_be_answered_after_the_take_deadline(self) -> None:
        nothing = [lambda: None] * 30
        code, _ = self.run_with(["wait seconds 5"], self.take, *nothing, lambda: self.append(line_of()), take_deadline=3)
        self.assertGreater(self.clock.seconds, 3)
        self.assertEqual(0, code)

    def test_the_wait_ends_with_the_game(self) -> None:
        alive = iter([True, True, False])
        code, printed = self.run_with(["state"], alive=lambda: next(alive))
        self.assertEqual(2, code)
        self.assertIn("the game's process ended, 0 of 1 replies", printed)
        self.assertEqual([], list(self.inbox.iterdir()))
        self.assertEqual(2, self.clock.polls)

    def test_the_replies_are_read_before_the_game_is_looked_at(self) -> None:
        # `quit` is answered just before the process ends.
        ended: list[bool] = []

        def quit_game() -> None:
            self.take()
            self.append(line_of())
            ended.append(True)

        code, _ = self.run_with(["quit"], quit_game, alive=lambda: not ended)
        self.assertEqual(0, code)


class MainTest(CodriverTest):
    def main_with(self, *arguments: str) -> mock.Mock:
        # main() sets the encoding of a real console; a StringIO has none.
        console = io.TextIOWrapper(io.BytesIO(), encoding="ascii")
        with (mock.patch.object(sys, "argv", ["codriver.py", *arguments]), mock.patch.object(sys, "stdout", console),
              mock.patch.dict(os.environ, {"OTH_GAME_FOLDER": str(self.folder)}),
              mock.patch.object(codriver, "run", return_value=1) as run):
            self.assertEqual(1, codriver.main())
        self.assertEqual("utf-8", console.encoding)
        return run

    def test_the_commands_given_follow_the_files(self) -> None:
        file = self.folder / "a.cmd"
        file.write_text("# FRONT →\nstate\n", encoding="utf-8")
        run = self.main_with(str(file), "-c", "ui Canvas", "-c", "quit", "--timeout", "7")
        run.assert_called_once_with(self.folder / "BepInEx" / "codriver", ["# FRONT →", "state", "ui Canvas", "quit"], 7)

    def test_no_command_is_a_wrong_use(self) -> None:
        with contextlib.redirect_stderr(io.StringIO()), self.assertRaises(SystemExit) as ended:
            self.main_with()
        self.assertEqual(2, ended.exception.code)


if __name__ == "__main__":
    unittest.main()
