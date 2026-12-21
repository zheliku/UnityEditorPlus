using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEditorPlus.Editor.FolderStyles;
using UnityEditorPlus.Editor.Hierarchy;
using UnityEditorPlus.Editor.Inspector;

namespace UnityEditorPlus.Editor.Tests
{
    public sealed class SettingsPersistenceTests
    {
        [UnityTest]
        public IEnumerator AllPagesOpenWithoutWritingProjectSettings()
        {
            string[] Files() => Directory.Exists(SettingsPaths.Directory)
                ? Directory.GetFiles(SettingsPaths.Directory, "*.asset")
                    .Select(File.ReadAllText).OrderBy(s => s).ToArray()
                : Array.Empty<string>();

            var before = Files();
            var providers = new SettingsProvider[]
            {
                new EditorPlusSettingsProvider(), new HierarchySettingsProvider(), new InspectorSettingsProvider(),
                new Project.ProjectSettingsProvider(), new FolderStyleSettingsProvider()
            };
            var window = ScriptableObject.CreateInstance<ProbeWindow>();
            try
            {
                window.position = new Rect(60, 60, 340, 650);
                window.ShowUtility();
                foreach (var provider in providers)
                {
                    provider.OnActivate("", null);
                    try
                    {
                        int draws = 0;
                        window.Draw = () =>
                        {
                            provider.OnGUI("");
                            draws++;
                        };
                        window.Repaint();
                        yield return null;
                        window.SendEvent(new Event { type = EventType.Layout });
                        window.SendEvent(new Event { type = EventType.Repaint });
                        Assert.That(window.Failure, Is.Null);
                        Assert.That(draws, Is.Positive);
                        var rows = window.RecordDraws();
                        Assert.That(rows.Any(row => row.Text == "Open"), Is.False);
                        if (provider is HierarchySettingsProvider)
                        {
                            float X(string label) => rows.First(row => row.Text == label).Left;
                            float heading = X("Components");
                            float child = X("Component Icons");
                            float detail = X("Icon Limit");
                            Assert.That(X("Hide Object Icons"), Is.EqualTo(X("Active Toggle")).Within(1));
                            Assert.That(heading, Is.InRange(3f, 16f));
                            Assert.That(child - heading, Is.EqualTo(15f).Within(1));
                            Assert.That(detail - child, Is.EqualTo(15f).Within(1));
                            Assert.That(X("Toggle Row"), Is.EqualTo(X("Enable Shortcuts")).Within(1));
                            Assert.That(X("Toggle Branch"), Is.EqualTo(X("Enable Shortcuts")).Within(1));
                            Debug.Log($"EDITORPLUS_LAYOUT {heading} / {child} / {detail}");
                        }
                        if (provider is EditorPlusSettingsProvider)
                        {
                            var row = rows.First(item => item.Text == "Alternate Row Color");
                            Assert.That(row.Rect.width, Is.GreaterThanOrEqualTo(
                                EditorStyles.label.CalcSize(new GUIContent(row.Text)).x - 1));
                        }
                        string directory = Environment.GetEnvironmentVariable("EDITORPLUS_CAPTURE");
                        if (!string.IsNullOrEmpty(directory))
                        {
                            ProbeWindow.CaptureWindow(window, directory, "narrow-" + provider.label);
                        }
                    }
                    finally
                    {
                        window.Draw = null;
                        provider.OnDeactivate();
                    }
                }
                Assert.That(Files(), Is.EqualTo(before));
            }
            finally
            {
                window.Close();
            }
        }

        [UnityTest]
        public IEnumerator AllFolderRulesShareOnePageAndSupportUndo()
        {
            const string path = SettingsPaths.Directory + "FolderStyleSettings.asset";
            var old = File.Exists(path) ? File.ReadAllBytes(path) : null;
            var settings = FolderStyleSettings.instance;
            string snapshot = EditorJsonUtility.ToJson(settings);
            var provider = new FolderStyleSettingsProvider();
            var window = ScriptableObject.CreateInstance<ProbeWindow>();
            settings._folders = FolderStyleSettings.CreateDefaults();
            settings.Refresh();
            int count = settings._folders.Count;
            provider.OnActivate("", null);
            try
            {
                window.position = new Rect(50, 50, 420, 350);
                Vector2 scroll = Vector2.zero;
                window.Draw = () =>
                {
                    using var viewport = new EditorGUILayout.ScrollViewScope(scroll);
                    scroll = viewport.scrollPosition;
                    provider.OnGUI("");
                };
                window.ShowUtility();
                yield return null;
                var rows = window.RecordDraws();
                Assert.That(rows.Any(row => row.Text.StartsWith("Page ", StringComparison.Ordinal)), Is.False);
                Assert.That(rows.Any(row => row.Text == "Scripts"), Is.True);
                Undo.IncrementCurrentGroup();
                window.Focus();
                window.Click("Scripts");
                window.TypeCharacter('Z');
                Undo.FlushUndoRecordObjects();
                Assert.That(settings._folders[0]._name, Does.Contain("Z"));
                Assert.That(File.ReadAllText(path), Does.Contain(settings._folders[0]._name));
                Undo.PerformUndo();
                yield return null;
                Assert.That(settings._folders[0]._name, Is.EqualTo("Scripts"));
                Undo.IncrementCurrentGroup();
                for (int step = 0; step < 8; step++)
                {
                    window.ScrollDown();
                    yield return null;
                }
                rows = window.RecordDraws();
                Assert.That(scroll.y, Is.Positive);
                Assert.That(rows.Any(row => row.Text == "AddressableAssetsData"), Is.True);
                window.Click("Add Folder Rule");
                Assert.That(window.Failure, Is.Null);
                Assert.That(settings._folders.Count, Is.EqualTo(count + 1));
                Assert.That(settings._folders[count]._name, Is.Empty);
                Assert.That(settings._folders[count]._icon, Is.Null);
                yield return null;
                Undo.IncrementCurrentGroup();
                window.ScrollDown();
                yield return null;
                window.Click("Restore Default Folders");
                Assert.That(settings._folders.Count, Is.EqualTo(30));
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                yield return null;
                Assert.That(settings._folders.Count, Is.EqualTo(count + 1));
                Assert.That(window.Failure, Is.Null);
            }
            finally
            {
                window.Close();
                provider.OnDeactivate();
                Undo.ClearUndo(settings);
                EditorJsonUtility.FromJsonOverwrite(snapshot, settings);
                settings.Apply();
                if (old == null) File.Delete(path);
                else File.WriteAllBytes(path, old);
            }
        }

        [UnityTest]
        public IEnumerator ChangeUndoRedoPersistsOnlyTheEditedModule()
        {
            const string path = SettingsPaths.Directory + "HierarchySettings.asset";
            const string project = SettingsPaths.Directory + "ProjectSettings.asset";
            var settings = HierarchySettings.instance;
            bool enabled = settings._enabled;
            var original = File.Exists(path) ? File.ReadAllBytes(path) : null;
            var other = File.Exists(project) ? File.ReadAllBytes(project) : null;
            try
            {
                Undo.IncrementCurrentGroup();
                var home = new EditorPlusSettingsProvider();
                var window = ScriptableObject.CreateInstance<ProbeWindow>();
                home.OnActivate("", null);
                try
                {
                    window.position = new Rect(50, 50, 340, 600);
                    window.Draw = () => home.OnGUI("");
                    window.ShowUtility();
                    yield return null;
                    window.ClickToggle("Hierarchy");
                    Assert.That(window.Failure, Is.Null);
                }
                finally
                {
                    window.Close();
                    home.OnDeactivate();
                }
                Undo.FlushUndoRecordObjects();
                Assert.That(settings._enabled, Is.EqualTo(!enabled));
                string changed = File.ReadAllText(path);
                Undo.PerformUndo();
                yield return null;
                Assert.That(settings._enabled, Is.EqualTo(enabled));
                Assert.That(File.ReadAllText(path), Is.Not.EqualTo(changed));
                Undo.PerformRedo();
                yield return null;
                Assert.That(settings._enabled, Is.EqualTo(!enabled));
                Assert.That(File.ReadAllText(path), Is.EqualTo(changed));
                Assert.That(File.Exists(project) ? File.ReadAllBytes(project) : null, Is.EqualTo(other));
            }
            finally
            {
                Undo.ClearUndo(settings);
                settings._enabled = enabled;
                settings.Apply();
                if (original == null) File.Delete(path);
                else File.WriteAllBytes(path, original);
            }
        }

        [UnityTest]
        public IEnumerator ShortcutRecordingUpdatesBothCommandsAndSupportsUndo()
        {
            const string path = SettingsPaths.Directory + "HierarchySettings.asset";
            var settings = HierarchySettings.instance;
            string original = EditorJsonUtility.ToJson(settings);
            var saved = File.Exists(path) ? File.ReadAllBytes(path) : null;
            var window = ScriptableObject.CreateInstance<ProbeWindow>();
            var page = new HierarchySettingsProvider();
            page.OnActivate("", null);
            try
            {
                settings.ResetValues();
                settings.Refresh();
                window.position = new Rect(40, 40, 390, 650);
                window.Draw = () => page.OnGUI("");
                window.ShowUtility();
                yield return null;
                window.Focus();
                window.ClickToggle("Hide Object Icons");
                Assert.That(settings._hideLeadingIcons, Is.True);
                Undo.IncrementCurrentGroup();
                window.Click("Record");
                void Key(KeyCode key, EventModifiers modifiers = 0)
                {
                    window.SendEvent(new Event { type = EventType.KeyDown, keyCode = key, modifiers = modifiers });
                    window.SendEvent(new Event { type = EventType.KeyUp, keyCode = key, modifiers = modifiers });
                }
                Key(KeyCode.K);
                yield return null;
                Assert.That(window.Failure, Is.Null);
                Assert.That(settings._shortcuts._toggle._key, Is.EqualTo(KeyCode.K));
                string branchLabel = EditorTestFixture.BranchLabel(KeyCode.K);
                Assert.That(window.RecordDraws().Any(row => row.Text == branchLabel), Is.True);
                Assert.That(File.ReadAllText(path), Does.Contain("_hideLeadingIcons: 1"));
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                yield return null;
                Assert.That(settings._shortcuts._toggle._key, Is.EqualTo(KeyCode.E));
                window.Click("Record");
                Key(KeyCode.E, EventModifiers.Alt);
                yield return null;
                string directory = Environment.GetEnvironmentVariable("EDITORPLUS_CAPTURE");
                if (!string.IsNullOrEmpty(directory)) ProbeWindow.CaptureWindow(window, directory, "branch-conflict");
                window.Click("Record");
                Key(KeyCode.E, EventModifiers.Shift);
                yield return null;
                Assert.That(settings._shortcuts._toggle._key, Is.EqualTo(KeyCode.E));
                Assert.That(settings._shortcuts.BranchModifiers, Is.EqualTo(ShortcutModifiers.Shift));
                window.Click("Record");
                Key(KeyCode.Escape);
                Assert.That(settings._shortcuts._toggle._key, Is.EqualTo(KeyCode.E));
                window.Click("Record");
                Key(KeyCode.Delete);
                yield return null;
                Assert.That(settings._shortcuts.Key, Is.EqualTo(KeyCode.None));
                window.Click("Record");
                Key(KeyCode.K, EditorTestFixture.ActionKey | EventModifiers.Alt);
                yield return null;
                var branch = ShortcutModifiers.Action | ShortcutModifiers.Alt;
                Assert.That(settings._shortcuts.BranchModifiers, Is.EqualTo(branch));
                Assert.That(File.ReadAllText(path), Does.Contain("_branchModifiers: " + (int)branch));
                if (!string.IsNullOrEmpty(directory)) ProbeWindow.CaptureWindow(window, directory, "custom-keys");
                window.Click("K");
                Key(KeyCode.A, EditorTestFixture.ActionKey);
                window.TypeCharacter('f');
                window.TypeCharacter('8');
                window.TypeCharacter('\n');
                yield return null;
                Assert.That(settings._shortcuts.Key, Is.EqualTo(KeyCode.F8));
                Assert.That(settings._shortcuts.BranchModifiers, Is.EqualTo(branch));
                Assert.That(File.ReadAllText(path), Does.Contain("_key: " + (int)KeyCode.F8));
                window.Click("Restore Defaults");
                Assert.That(settings._shortcuts._toggle._key, Is.EqualTo(KeyCode.E));
                Assert.That(settings._shortcuts.BranchModifiers, Is.EqualTo(ShortcutModifiers.Action));
                Assert.That(settings._hideLeadingIcons, Is.False);
                Assert.That(window.Failure, Is.Null);
            }
            finally
            {
                window.Close();
                page.OnDeactivate();
                Undo.ClearUndo(settings);
                EditorJsonUtility.FromJsonOverwrite(original, settings);
                settings.Apply();
                if (saved == null) File.Delete(path);
                else File.WriteAllBytes(path, saved);
            }
        }

        [UnityTest]
        public IEnumerator UndoAnUnrelatedObjectDoesNotWriteAnySettings()
        {
            string[] Snapshot() => Directory.Exists(SettingsPaths.Directory)
                ? Directory.GetFiles(SettingsPaths.Directory, "*.asset").OrderBy(s => s)
                    .Select(file => file + File.GetLastWriteTimeUtc(file).Ticks).ToArray()
                : Array.Empty<string>();
            var before = Snapshot();
            Undo.IncrementCurrentGroup();
            var target = new GameObject("Editor Plus Undo Probe");
            Undo.RegisterCreatedObjectUndo(target, "Temporary GameObject");
            Undo.IncrementCurrentGroup();
            Undo.PerformUndo();
            yield return null;
            Assert.That(target == null, Is.True);
            Assert.That(Snapshot(), Is.EqualTo(before));
        }
    }
}
