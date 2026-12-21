"""Run with python -B -m unittest discover -s Tools."""

from contextlib import redirect_stdout
from io import StringIO
from pathlib import Path
from tempfile import TemporaryDirectory
import tarfile
import unittest
from unittest.mock import patch

import migrate_workspace
import release


class MigrationTests(unittest.TestCase):
    def setUp(self):
        temp = TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.project = Path(temp.name)
        self.source = self.project / "ProjectSettings/ModernGameFramework.Editor.asset"
        self.source.parent.mkdir()
        self.output = self.source.parent / "EditorPlus"
        self.header = """%YAML 1.1
MonoBehaviour:
  m_Script: {fileID: 11500000}
  _hierarchy: 1
  _project: 0
  _hierarchyLines: 1
  _projectLines: 0
  _components: 1
  _activeToggle: 1
  _maxIcons: 7
  _alternateRows: 1
  _separators: 0
  _folderColors: 1
  _lineColor: {r: 1, g: 0, b: 0, a: 1}
  _rowColor: {r: 0, g: 1, b: 0, a: 1}
  _folders:"""

    def migrate(self):
        with redirect_stdout(StringIO()):
            migrate_workspace.migrate(self.project)

    def test_migrate_preserves_rules_and_existing_files(self):
        rules = "\n  - _name: 场景\n    _recursive: 1\n"
        self.source.write_text(self.header + rules + "  _unused: 0\n", encoding="utf-8-sig")
        original = self.source.read_bytes()
        self.output.mkdir()
        existing = self.output / "ProjectSettings.asset"
        existing.write_bytes(b"unchanged")
        self.migrate()
        before = {path.name: path.read_bytes() for path in self.output.iterdir()}
        self.migrate()
        self.assertEqual(before, {path.name: path.read_bytes() for path in self.output.iterdir()})
        self.assertEqual(len(before), 5)
        self.assertEqual(existing.read_bytes(), b"unchanged")
        self.assertEqual(self.source.read_bytes(), original)
        self.assertIn(b"_maxIcons: 7", before["HierarchySettings.asset"])
        self.assertIn(b"_enabled: 0", before["InspectorSettings.asset"])
        self.assertTrue(before["FolderStyleSettings.asset"].endswith(rules.encode()))

    def test_invalid_input_leaves_no_partial_files(self):
        for invalid in ("binary", self.header, self.header.replace("_maxIcons", "_other") + " []"):
            with self.subTest(invalid=invalid):
                self.source.write_text(invalid, encoding="utf-8")
                with self.assertRaises(ValueError):
                    self.migrate()
                self.assertFalse(self.output.exists())

    def test_empty_list(self):
        self.source.write_text(self.header + " []\n", encoding="utf-8")
        self.migrate()
        self.assertIn(b"_folders: []", (self.output / "FolderStyleSettings.asset").read_bytes())


class ReleaseTests(unittest.TestCase):
    def test_invalid_assets_are_rejected(self):
        with TemporaryDirectory() as temp, patch.object(release, "PACKAGE", Path(temp)):
            icon = Path(temp) / "Example.png"
            icon.write_bytes(release.PNG_HEADER)
            with self.assertRaisesRegex(ValueError, "Missing meta"):
                release.collect_package()
            meta = Path(str(icon) + ".meta")
            meta.write_text("guid: " + "1" * 32, encoding="utf-8")
            icon.write_bytes(b"version https://git-lfs.github.com/spec/v1")
            with self.assertRaisesRegex(ValueError, "LFS pointer"):
                release.collect_package()
            icon.write_bytes(release.PNG_HEADER)
            (Path(temp) / "Other.png").write_bytes(release.PNG_HEADER)
            (Path(temp) / "Other.png.meta").write_bytes(meta.read_bytes())
            with self.assertRaisesRegex(ValueError, "Duplicate GUID"):
                release.collect_package()

    def test_builds_are_reproducible(self):
        files = release.collect_package()
        info = release.validate(files)
        with TemporaryDirectory() as temp, patch.object(release, "ROOT", Path(temp)), redirect_stdout(StringIO()):
            release.build(files, info)
            package = next(Path(temp).glob("Builds/*.tgz"))
            first = package.read_bytes()
            release.build(files, info)
            self.assertEqual(package.read_bytes(), first)

    def test_unitypackage_preserves_meta_and_only_ships_the_editor(self):
        files = release.collect_package()
        info = release.validate(files)
        with TemporaryDirectory() as temp, patch.object(release, "ROOT", Path(temp)), redirect_stdout(StringIO()):
            with self.assertRaisesRegex(ValueError, "Git tag"):
                release.build_unitypackage(files, info, "v0.0.0-invalid")
            tag = "v" + info["version"]
            release.build_unitypackage(files, info, tag)
            package = Path(temp) / "Builds" / f"UnityEditorPlus-{info['version']}.unitypackage"
            first = package.read_bytes()
            release.build_unitypackage(files, info, tag)
            self.assertEqual(first, package.read_bytes())
            with tarfile.open(package) as archive:
                contents = {member.name: archive.extractfile(member).read() for member in archive}
            actual = {}
            for entry, data in contents.items():
                guid, field = entry.split("/")
                path = contents[guid + "/pathname"].decode()
                self.assertTrue(path == release.ASSET_ROOT or path.startswith(release.ASSET_ROOT + "/"))
                self.assertNotIn("..", Path(path).parts)
                if field == "pathname":
                    self.assertEqual(guid, release.read_guid(contents[guid + "/asset.meta"]))
                elif path != release.ASSET_ROOT:
                    self.assertIn(field, {"asset", "asset.meta"})
                    relative = path[len(release.ASSET_ROOT) + 1:]
                    actual[relative + (".meta" if field == "asset.meta" else "")] = data
            expected = {k: v for k, v in files.items() if k == "Editor.meta" or k.startswith("Editor/")
                        or k.endswith((".md", ".md.meta"))}
            self.assertEqual(actual, expected)
            notes = (package.parent / "release-notes.md").read_text(encoding="utf-8")
            self.assertIn(package.name, notes)
            self.assertIn(release.installation_url(info), notes)
            self.assertNotIn("#" + tag, notes)

    def test_git_url_does_not_change_with_versions(self):
        info = release.validate(release.collect_package())
        expected = "https://github.com/zheliku/UnityEditorPlus.git?path=/Packages/com.zheliku.unity-editor-plus"
        self.assertEqual(release.installation_url(info), expected)
        self.assertEqual(release.installation_url(dict(info, version="2.3.4")), expected)

    def test_release_notes_are_limited_to_the_selected_version(self):
        text = b"# Changelog\n\n## [1.0.0] - 2026-12-21\n\nNew\n\n## [0.1.0] - 2026-12-20\n\nOld"
        files = {"CHANGELOG.md": text}
        self.assertEqual(release.release_notes(files, {"version": "1.0.0"}), "New")
        with self.assertRaisesRegex(ValueError, "changelog"):
            release.release_notes(files, {"version": "2.0.0"})
