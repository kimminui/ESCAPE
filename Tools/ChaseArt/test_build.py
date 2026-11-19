"""Check that chase art IDs stay identical across operating systems.

Run from the repository root: python3 -B -m unittest discover -s Tools/ChaseArt -p "test_*.py" -v
"""
import filecmp
from pathlib import Path, PurePosixPath, PureWindowsPath
import re
import shutil
import subprocess
import sys
import tempfile
import unittest

import Build

ASSETS = Build.PACK.parent
TOOLS = Path(__file__).resolve().parent
FRAME = re.compile(r"name: (\w+_\d\d)\n.*?spriteID: (\w+)\n\s+internalID: (-?\d+)", re.S)
SHEET = re.compile(r"^    spriteID: (\w+)$", re.M)


def stored_metas():
    return [ASSETS / "ChaseArt.meta"] + sorted(Build.PACK.glob("**/*.meta"))


def asset_path(meta, base):
    """Rebuild the asset path of a .meta under another OS's checkout root."""
    parts = meta.with_suffix("").relative_to(ASSETS).parts
    return base.joinpath(*parts)


class AssetKeyTests(unittest.TestCase):
    def test_windows_and_posix_paths_share_key(self):
        windows = Build.asset_key(PureWindowsPath(r"C:\ESCAPE\Assets\ChaseArt\Characters\PlayerRun.png"),
                                  PureWindowsPath(r"C:\ESCAPE\Assets"))
        posix = Build.asset_key(PurePosixPath("/home/dev/ESCAPE/Assets/ChaseArt/Characters/PlayerRun.png"),
                                PurePosixPath("/home/dev/ESCAPE/Assets"))
        self.assertEqual("ChaseArt/Characters/PlayerRun.png", windows)
        self.assertEqual(posix, windows)

    def test_known_player_run_frame_id(self):
        # Issue #19: the Windows path produced 668620906991968507 instead of the stored ID.
        key = Build.asset_key(PureWindowsPath(r"D:\work\Assets\ChaseArt\Characters\PlayerRun.png"),
                              PureWindowsPath(r"D:\work\Assets"))
        self.assertEqual(888620722552247253, int(Build.stable_id(f"{key}:local:0")[:15], 16))

    def test_stored_ids_match_keys_from_every_os(self):
        roots = {
            "posix": PurePosixPath("/home/dev/ESCAPE/Assets"),
            "windows": PureWindowsPath(r"C:\Users\dev\ESCAPE\Assets"),
        }
        metas = stored_metas()
        self.assertTrue(metas, "Assets/ChaseArt should contain .meta files")
        frames = 0
        for meta in metas:
            text = meta.read_text(encoding="utf-8")
            guid = re.search(r"^guid: (\w+)$", text, re.M).group(1)
            entries = FRAME.findall(text)
            frames += len(entries)
            for os_name, root in roots.items():
                key = Build.asset_key(asset_path(meta, root), root)
                with self.subTest(meta=meta.relative_to(ASSETS).as_posix(), os=os_name):
                    self.assertEqual(guid, Build.stable_id(key)[:32])
                    for i, (name, sprite_id, internal_id) in enumerate(entries):
                        self.assertTrue(name.endswith(f"_{i:02d}"))
                        self.assertEqual(sprite_id, Build.stable_id(f"{key}:{i}")[:32])
                        self.assertEqual(int(internal_id), int(Build.stable_id(f"{key}:local:{i}")[:15], 16))
                    if "TextureImporter:" in text:
                        self.assertEqual(SHEET.search(text).group(1), Build.stable_id(key + ":sheet")[:32])
        self.assertGreater(frames, 0, "Sliced sprite sheets should store frame IDs")
        print(f"\nChecked {len(metas)} .meta GUIDs and {frames} frame IDs against POSIX and Windows keys.")


class RebuildTests(unittest.TestCase):
    def test_rebuild_reproduces_stored_files(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            shutil.copytree(TOOLS, root / "Tools" / "ChaseArt", ignore=shutil.ignore_patterns("__pycache__"))
            shutil.copytree(Build.PACK, root / "Assets" / "ChaseArt")
            shutil.copy2(ASSETS / "ChaseArt.meta", root / "Assets" / "ChaseArt.meta")

            result = subprocess.run([sys.executable, "-B", str(root / "Tools" / "ChaseArt" / "Build.py")],
                                    cwd=root, capture_output=True, text=True)
            self.assertEqual(0, result.returncode, result.stderr)

            for stored, rebuilt in ((Build.PACK, root / "Assets" / "ChaseArt"),
                                    (Build.SOURCES, root / "Tools" / "ChaseArt" / "Layers"),
                                    (ASSETS / "ChaseArt.meta", root / "Assets" / "ChaseArt.meta")):
                self.assertEqual([], differences(stored, rebuilt), f"Rebuild changed files under {stored}")


def differences(stored, rebuilt):
    if stored.is_file():
        return [] if filecmp.cmp(stored, rebuilt, shallow=False) else [stored.name]
    names = {p.relative_to(stored).as_posix() for p in stored.rglob("*") if p.is_file()}
    rebuilt_names = {p.relative_to(rebuilt).as_posix() for p in rebuilt.rglob("*") if p.is_file()}
    changed = sorted(names ^ rebuilt_names)
    changed += [n for n in sorted(names & rebuilt_names)
                if not filecmp.cmp(stored / n, rebuilt / n, shallow=False)]
    return changed


if __name__ == "__main__":
    unittest.main()
