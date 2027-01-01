"""The player's save around a run of the game: a proven copy before, the save put back after (ADR-023).

Every file of the save's folders is compared by its content: a backup is used only once it has been read back
and found equal to the save, and a save counts as put back only once it equals its backup.
"""
from __future__ import annotations

import os
import re
import shutil
import time
import zipfile
import zlib
from pathlib import Path

# Screenshots (hundreds of MB) is left out: a run cannot break it.
SAVE_FOLDERS = ("Saves", "Settings", "LocalLiveries")
SAVE_ENTRY = re.compile(rf"[^/\\:]+/({'|'.join(SAVE_FOLDERS)})/[^\\:]+")
# A backup equal to the newest one is not written again, so these are 30 states of the save, not 30 runs.
BACKUPS_KEPT = 30
# What a run left in the save, put aside before the save is put back: apart, so runs never push out the history.
REPLACED_FOLDER = "replaced"
REPLACED_KEPT = 10
PENDING = "run-in-progress.txt"
UNREADABLE = (OSError, EOFError, zipfile.BadZipFile, zlib.error)


def scope(name: str) -> str:
    """The account and folder of a file: what a backup does not hold at all, putting it back leaves alone."""
    return "/".join(name.split("/")[:2])


def flush_to_disk(path: Path) -> None:
    """Without it a power cut can leave an empty file under the final name."""
    with path.open("r+b") as file:
        os.fsync(file.fileno())


class SaveBackups:
    """The save under `root` (a folder per Steam account), its zips in `folder`, copied to `second_folder`."""

    def __init__(self, root: Path, folder: Path, second_folder: Path | None) -> None:
        self.root = root
        self.folder = folder
        self.second_folder = second_folder
        self.pending_file = folder / PENDING

    def save_files(self) -> dict[str, Path]:
        if not self.root.is_dir():
            raise SystemExit(f"game: no save folder at {self.root}")
        return {
            path.relative_to(self.root).as_posix(): path
            for account in sorted(self.root.iterdir()) if account.is_dir()
            for name in SAVE_FOLDERS
            for path in sorted((account / name).rglob("*")) if path.is_file()
        }

    def differences(self, backup: Path) -> list[str]:
        """The files whose content is not the backup's, those only one side has included."""
        files = self.save_files()
        with zipfile.ZipFile(backup) as archive:
            names = set(archive.namelist())
            changed = {name for name in names & files.keys() if archive.read(name) != files[name].read_bytes()}
        return sorted(changed | (names ^ files.keys()))

    def back_up(self, needed: Path | None = None) -> Path:
        """Returns a zip that holds the save as it is now: the newest one when nothing changed since.
        The rotation spares `needed`, a backup about to be put back."""
        self.folder.mkdir(parents=True, exist_ok=True)
        target = self.unchanged_newest() or self.write(self.folder, BACKUPS_KEPT, needed)
        self.copy_to_second_folder(target, needed)
        return target

    def zips(self, folder: Path) -> list[Path]:
        return sorted(folder.glob("*.zip"))

    def unchanged_newest(self) -> Path | None:
        zips = self.zips(self.folder)
        if not zips:
            return None
        try:
            if self.differences(zips[-1]):
                return None
        except UNREADABLE as error:
            print(f"game: WARNING: the backup {zips[-1]} cannot be read ({error}): a new one is written")
            return None
        print(f"game: save unchanged since the backup {zips[-1]}, read back and equal")
        return zips[-1]

    def write(self, folder: Path, kept: int, needed: Path | None = None) -> Path:
        files = self.save_files()
        if not files:
            raise SystemExit(f"game: nothing to back up under {self.root}")
        folder.mkdir(parents=True, exist_ok=True)
        target = self.free_name(folder)
        # Named .zip only once proven: an interrupted write is never taken for a backup.
        part = target.with_suffix(".part")
        with zipfile.ZipFile(part, "w", zipfile.ZIP_DEFLATED) as archive:
            for name, path in files.items():
                archive.write(path, name)
        different = self.differences(part)
        if different:
            part.unlink()
            raise SystemExit(f"game: the backup does not match the save, which something may be writing: {', '.join(different)}")
        flush_to_disk(part)
        part.rename(target)
        print(f"game: save backed up to {target} ({len(files)} files, {target.stat().st_size / 1e6:.1f} MB), read back and equal")
        self.prune(folder, kept, [target, needed, self.pending()])
        return target

    def free_name(self, folder: Path) -> Path:
        while (target := folder / (time.strftime("%Y%m%d-%H%M%S") + ".zip")).exists():
            time.sleep(0.1)
        return target

    def prune(self, folder: Path, kept: int, spared: list[Path | None]) -> None:
        # The one just written is spared too: it is not the last by name when the clock was set back.
        names = {path.name for path in spared if path}
        for old in self.zips(folder)[:-kept]:
            if old.name not in names:
                old.unlink()
                print(f"game: removed the old backup {old}, {kept} newest kept")

    def copy_to_second_folder(self, source: Path, needed: Path | None) -> None:
        """A second disk guards against the loss of the first. Its absence is said, and stops nothing."""
        if self.second_folder is None:
            print("game: no second folder is set for the save's backups: they are on one disk only")
            return
        target = self.second_folder / source.name
        try:
            self.second_folder.mkdir(parents=True, exist_ok=True)
            if not target.is_file() or target.read_bytes() != source.read_bytes():
                part = target.with_suffix(".part")
                shutil.copyfile(source, part)
                if part.read_bytes() != source.read_bytes():
                    raise OSError(f"{part} differs from {source}")
                flush_to_disk(part)
                os.replace(part, target)
                self.prune(self.second_folder, BACKUPS_KEPT, [target, needed, self.pending()])
            print(f"game: second copy of the backup at {target}")
        except OSError as error:
            print(f"game: WARNING: no second copy of the save's backup: {error}")

    def pending(self) -> Path | None:
        """The backup of a run whose save was not put back yet."""
        if not self.pending_file.is_file():
            return None
        return self.folder / self.pending_lines()[0]

    def pending_lines(self) -> list[str]:
        """The pending run's backup, then, once the game started, its process and the one that holds Steam."""
        return self.pending_file.read_text(encoding="utf-8").splitlines()

    def process_id(self) -> int | None:
        """The process of the pending run's game, None when it was cut before the game started."""
        lines = self.pending_lines()
        return int(lines[1]) if len(lines) > 1 else None

    def hold_id(self) -> int | None:
        """The process that holds Steam for the pending run, None when the run does not name it."""
        lines = self.pending_lines()
        return int(lines[2]) if len(lines) > 2 else None

    def begin(self) -> None:
        """Before the game starts: from here on, the save is the run's until `end`."""
        backup = self.back_up()
        if self.pending_file.exists():
            raise SystemExit("game: a run is already pending: its backup must not be forgotten")
        # Written whole under another name first: a cut here leaves no file, never an empty one.
        part = self.pending_file.with_suffix(".part")
        part.write_text(backup.name + "\n", encoding="utf-8")
        flush_to_disk(part)
        part.rename(self.pending_file)

    def started(self, process_id: int, hold_id: int) -> None:
        with self.pending_file.open("a", encoding="utf-8") as file:
            file.write(f"{process_id}\n{hold_id}\n")

    def end(self) -> None:
        """Once the game closed: the save is put back as it was at `begin`, and what the run left is put aside."""
        backup = self.pending()
        if backup is None:
            raise SystemExit("game: no run is pending: the save is not put back")
        if self.save_files():
            self.write(self.folder / REPLACED_FOLDER, REPLACED_KEPT)
        self.put_back(backup, whole=True)
        self.pending_file.unlink()

    def left_by_cut_run(self) -> bool:
        """Whether a run was cut before it put the save back. The player may have played since, so they choose."""
        backup = self.pending()
        if backup is None:
            return False
        try:
            different = self.differences(backup)
        except UNREADABLE as error:
            print(f"game: the last run was cut, and its backup {backup} cannot be read: {error}")
        else:
            if not different:
                print("game: the last run was cut, and the save is as before it")
                self.pending_file.unlink()
                return False
            print(f"game: the last run was cut before it put the save back; changed since: {', '.join(different)}")
        print(f"game: nothing is launched until one of these is run:\n"
              f"  game.py restore   puts back the save of before that run ({backup.name})\n"
              f"  game.py keep      keeps the save as it is now, if you played since")
        return True

    def restore(self, chosen: Path | None) -> int:
        """Puts back the chosen backup, or the cut run's. The save it replaces is backed up first."""
        backup = chosen or self.pending()
        if backup is None:
            print(f"game: no run was cut: name the backup to put back, one of {self.folder}")
            return 2
        if not backup.is_file():
            backup = self.folder / backup.name
        refusal = self.not_a_backup(backup)
        if refusal:
            print(f"game: {backup} is not put back, nothing was changed: {refusal}")
            return 2
        # A lost save is what a restore is for: there is then nothing to back up first.
        if self.root.is_dir() and self.save_files():
            self.back_up(needed=backup)
        # The cut run's backup held all of the save; an older one may not know a folder made since.
        self.put_back(backup, whole=backup == self.pending())
        self.pending_file.unlink(missing_ok=True)
        return 0

    def keep(self) -> int:
        self.back_up()
        self.pending_file.unlink(missing_ok=True)
        print("game: the save is kept as it is")
        return 0

    def not_a_backup(self, path: Path) -> str | None:
        """Why the file cannot be put back over the save, None when it can."""
        try:
            with zipfile.ZipFile(path) as archive:
                names = archive.namelist()
                damaged = archive.testzip()
        except UNREADABLE as error:
            return f"it cannot be read ({error})"
        strangers = [name for name in names if not SAVE_ENTRY.fullmatch(name) or ".." in name.split("/")]
        if damaged or strangers:
            return f"damaged: {damaged}" if damaged else f"not files of a save: {', '.join(strangers[:3])}"
        return None if names else "it is empty"

    def to_put_back(self, backup: Path, whole: bool) -> list[str]:
        if whole:
            return self.differences(backup)
        with zipfile.ZipFile(backup) as archive:
            scopes = {scope(name) for name in archive.namelist()}
        return [name for name in self.differences(backup) if scope(name) in scopes]

    def put_back(self, backup: Path, whole: bool = False) -> None:
        """`whole`: the backup held all of the save, so an account or a folder it lacks was made since, and goes."""
        self.root.mkdir(parents=True, exist_ok=True)
        refusal = self.not_a_backup(backup)
        if refusal:
            raise SystemExit(f"game: the save is NOT put back from {backup}: {refusal}")
        different = self.to_put_back(backup, whole)
        with zipfile.ZipFile(backup) as archive:
            names = set(archive.namelist())
            # Removed first: a name that changed by its case alone is one file on Windows.
            for name in sorted(different, key=lambda name: name in names):
                path = self.root / name
                if name not in names:
                    path.unlink()
                    continue
                path.parent.mkdir(parents=True, exist_ok=True)
                # Beside the file, then over it: a cut here leaves the whole old file or the whole new one.
                part = path.with_name(path.name + ".part")
                part.write_bytes(archive.read(name))
                flush_to_disk(part)
                os.replace(part, path)
        still = self.to_put_back(backup, whole)
        if still:
            raise SystemExit(f"game: the save is NOT put back, these differ from {backup}: {', '.join(still)}")
        print(f"game: save equal to {backup}, put back: {', '.join(different) or 'nothing had changed'}")
