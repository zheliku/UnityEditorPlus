using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEditorPlus.Editor.Hierarchy;
using Object = UnityEngine.Object;
#if UNITY_6000_3_OR_NEWER
using ItemId = UnityEngine.EntityId;
using TreeState = UnityEditor.IMGUI.Controls.TreeViewState<UnityEngine.EntityId>;
#else
using ItemId = System.Int32;
using TreeState = UnityEditor.IMGUI.Controls.TreeViewState;
#endif
#if UNITY_6000_5_OR_NEWER
using Unity.Hierarchy;
using Unity.Hierarchy.Editor;
using UnityEngine.UIElements;
#endif

namespace UnityEditorPlus.Editor.Tests
{
    public sealed class TreeShortcutTests : EditorTestFixture
    {
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        private static ItemId Id(Object target)
        {
#if UNITY_6000_3_OR_NEWER
            return target.GetEntityId();
#else
            return target.GetInstanceID();
#endif
        }

        private static void ExecuteAt(EditorWindow window, KeyCode key, EventModifiers modifiers, Vector2? point = null)
        {
            var input = new Event { type = EventType.KeyDown, keyCode = key, modifiers = modifiers };
            Assert.That(TreeShortcutRouter.TryExecute(window, point, input), Is.True, $"{modifiers} {key}");
        }

        private static Vector2 MovePointer(EditorWindow window, Vector2 point)
        {
            var move = new Event { type = EventType.MouseMove, mousePosition = point };
            window.SendEvent(move);
            var position = TreeShortcutRouter.GetPointer(window, move);
            Assert.That(Vector2.Distance(position, point), Is.LessThan(1f));
            return position;
        }

        private static void SendKey(EditorWindow window, KeyCode key, EventModifiers modifiers = 0)
        {
            // 多个编辑器并行运行或导入资源时窗口可能失焦。SendEvent 本身不会转移焦点。
            window.Focus();
            Assert.That(EditorWindow.focusedWindow, Is.SameAs(window));
            window.SendEvent(new Event { type = EventType.MouseMove, mousePosition = new Vector2(4, 4) });
            window.SendEvent(new Event { type = EventType.KeyDown, keyCode = key, modifiers = modifiers });
            window.SendEvent(new Event { type = EventType.KeyUp, keyCode = key, modifiers = modifiers });
        }

        private static void CheckBranchCombinations(EditorWindow window, TreeShortcuts shortcuts,
            Func<bool> isExpanded)
        {
            var original = shortcuts._branchModifiers;
            foreach (var modifiers in new[] { ActionKey, ActionKey | EventModifiers.Alt,
                         EventModifiers.Alt | EventModifiers.Shift })
            {
                shortcuts._branchModifiers = TreeShortcuts.GetModifiers(modifiers);
                SendKey(window, KeyCode.E, modifiers);
                Assert.That(isExpanded(), Is.True, $"Expand with {modifiers}");
                SendKey(window, KeyCode.E, modifiers);
                Assert.That(isExpanded(), Is.False, $"Collapse with {modifiers}");
            }
            shortcuts._branchModifiers = original;
        }

        [TestCase(" k ", KeyCode.K)]
        [TestCase("9", KeyCode.Alpha9)]
        [TestCase("F8", KeyCode.F8)]
        [TestCase("", KeyCode.None)]
        public void ManualKeyNamesIgnoreCaseAndUseDigitKeys(string text, KeyCode expected)
        {
            Assert.That(TreeShortcutFields.TryParseKey(text, out var key), Is.True);
            Assert.That(key, Is.EqualTo(expected));
        }

        [Test]
        public void InvalidOrReservedKeysCannotReplaceTheBinding()
        {
            foreach (string text in new[] { "Ctrl+K", "LeftAlt", "RightShift", "LeftArrow", "999", "A,B", "Mouse0" })
                Assert.That(TreeShortcutFields.TryParseKey(text, out _), Is.False, text);
        }

        [Test]
        public void BranchRequiresEveryChosenModifier()
        {
            var keys = new TreeShortcuts { _branchModifiers = ShortcutModifiers.Action | ShortcutModifiers.Alt };
            var input = new Event { type = EventType.KeyDown, keyCode = KeyCode.E, modifiers = ActionKey };
            Assert.That(keys.TryGetCommand(input, out _), Is.False);
            input.modifiers |= EventModifiers.Alt;
            Assert.That(keys.TryGetCommand(input, out var command), Is.True);
            Assert.That(command, Is.EqualTo(TreeCommand.ToggleBranch));
            input.modifiers |= EventModifiers.Shift;
            Assert.That(keys.TryGetCommand(input, out _), Is.False);
            keys._branchModifiers = ShortcutModifiers.None;
            input.modifiers = ActionKey;
            Assert.That(keys.TryGetCommand(input, out _), Is.True);
        }

        [Test]
        public void ShortcutsIgnoreKeyUpAndRequireExactModifiers()
        {
            var hierarchy = HierarchySettings.instance._shortcuts;
            var project = Project.ProjectSettings.instance._shortcuts;
            var key = new Event { type = EventType.KeyDown, keyCode = KeyCode.E };
            Assert.That(hierarchy.TryGetCommand(key, out var command), Is.True);
            Assert.That(command, Is.EqualTo(TreeCommand.Toggle));
            key.modifiers = EventModifiers.Alt;
            Assert.That(hierarchy.TryGetCommand(key, out _), Is.False);
            hierarchy._toggle._key = KeyCode.K;
            key.keyCode = KeyCode.K;
            key.modifiers = ActionKey;
            Assert.That(hierarchy.TryGetCommand(key, out command), Is.True);
            Assert.That(command, Is.EqualTo(TreeCommand.ToggleBranch));
            Assert.That(project.TryGetCommand(key, out _), Is.False);
            key.type = EventType.KeyUp;
            Assert.That(hierarchy.TryGetCommand(key, out _), Is.False);
            key.type = EventType.KeyDown;
            key.keyCode = KeyCode.E;
            key.modifiers = EventModifiers.CapsLock;
            Assert.That(project.TryGetCommand(key, out _), Is.True);
            project._enabled = false;
            Assert.That(project.TryGetCommand(key, out _), Is.False);
        }

        [UnityTest]
        public IEnumerator RebindingInSettingsImmediatelyUpdatesOpenTrees()
        {
            var root = BuildHierarchy();
            var child = root.transform.Find("Pilot").gameObject;
            var sibling = new GameObject("Sibling");
            new GameObject("Unrelated").transform.SetParent(sibling.transform);
            var previous = Selection.activeObject;
            var hierarchy = (EditorWindow)ScriptableObject.CreateInstance(ClassicTreeAdapter.HierarchyWindowType);
            var project = (EditorWindow)ScriptableObject.CreateInstance(ClassicTreeAdapter.ProjectWindowType);
            string guid = AssetDatabase.CreateFolder("Assets", "EP-Keys-" + Guid.NewGuid().ToString("N"));
            string path = AssetDatabase.GUIDToAssetPath(guid);
            try
            {
                AssetDatabase.CreateFolder(path, "Nested");
                AssetDatabase.CreateFolder(path + "/Nested", "Leaf");
                var parent = AssetDatabase.LoadAssetAtPath<DefaultAsset>(path);
                var nested = AssetDatabase.LoadAssetAtPath<DefaultAsset>(path + "/Nested");
                hierarchy.ShowUtility();
                project.ShowUtility();
                yield return null;
                yield return RecordBinding(new HierarchySettingsProvider(), KeyCode.K);
                Assert.That(HierarchySettings.instance._shortcuts.Key, Is.EqualTo(KeyCode.K));
                Assert.That(Project.ProjectSettings.instance._shortcuts.Key, Is.EqualTo(KeyCode.E));
                yield return RecordBinding(new Project.ProjectSettingsProvider(), KeyCode.J);
                Assert.That(Project.ProjectSettings.instance._shortcuts.Key, Is.EqualTo(KeyCode.J));
                Selection.activeGameObject = root;
                yield return Capture(hierarchy, "rebound-start", 520);
                var tree = ClassicTreeAdapter.GetHierarchyTree(hierarchy);
                var state = (TreeState)tree.GetType().GetProperty("state", Flags).GetValue(tree);
                SendKey(hierarchy, KeyCode.E);
                Assert.That(state.expandedIDs.Contains(Id(root)), Is.False);
                SendKey(hierarchy, KeyCode.K);
                Assert.That(state.expandedIDs.Contains(Id(root)), Is.True);
                Assert.That(state.expandedIDs.Contains(Id(child)), Is.False);
                SendKey(hierarchy, KeyCode.K);
                SendKey(hierarchy, KeyCode.K, ActionKey);
                yield return Capture(hierarchy, "rebound-branch", 520);
                Assert.That(state.expandedIDs.Contains(Id(child)), Is.True);
                Assert.That(state.expandedIDs.Contains(Id(sibling)), Is.False);
                SendKey(hierarchy, KeyCode.K, ActionKey);
                Assert.That(state.expandedIDs.Contains(Id(root)), Is.False);
                Assert.That(state.expandedIDs.Contains(Id(child)), Is.False);

                var type = project.GetType();
                var mode = type.GetMethod("SetViewMode", Flags);
                mode.Invoke(project, new[] { Enum.ToObject(mode.GetParameters()[0].ParameterType, 0) });
                yield return null;
                Selection.activeObject = parent;
                type.GetMethod("FrameObject", Flags).Invoke(project, new object[] { Id(parent), false });
                yield return Capture(project, "project-rebound", 730);
                var folders = (TreeState)type.GetField("m_AssetTreeState", Flags).GetValue(project);
                folders.selectedIDs.Clear();
                folders.selectedIDs.Add(Id(parent));
                folders.lastClickedID = Id(parent);
                bool original = folders.expandedIDs.Contains(Id(parent));
                SendKey(project, KeyCode.E);
                Assert.That(folders.expandedIDs.Contains(Id(parent)), Is.EqualTo(original));
                SendKey(project, KeyCode.J);
                Assert.That(folders.expandedIDs.Contains(Id(parent)), Is.EqualTo(!original));
                if (!original) SendKey(project, KeyCode.J);
                SendKey(project, KeyCode.J, ActionKey);
                Assert.That(folders.expandedIDs.Contains(Id(nested)), Is.True);
                SendKey(project, KeyCode.J, ActionKey);
                Assert.That(folders.expandedIDs.Contains(Id(nested)), Is.False);
            }
            finally
            {
                Selection.activeObject = previous;
                hierarchy.Close();
                project.Close();
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(sibling);
                AssetDatabase.DeleteAsset(path);
            }
        }

        private static IEnumerator RecordBinding(SettingsProvider provider, KeyCode key)
        {
            bool hierarchy = provider is HierarchySettingsProvider;
            string name = hierarchy ? "HierarchySettings" : "ProjectSettings";
            string path = SettingsPaths.Directory + name + ".asset";
            var saved = File.Exists(path) ? File.ReadAllBytes(path) : null;
            var window = ScriptableObject.CreateInstance<ProbeWindow>();
            provider.OnActivate("", null);
            try
            {
                window.position = new Rect(40, 40, 440, 610);
                window.Draw = () => provider.OnGUI("");
                window.ShowUtility();
                yield return null;
                window.Focus();
                window.Click("Record");
                window.SendEvent(new Event { type = EventType.KeyDown, keyCode = key });
                window.SendEvent(new Event { type = EventType.KeyUp, keyCode = key });
                yield return null;
                Assert.That(window.Failure, Is.Null);
                Assert.That(window.RecordDraws().Any(row => row.Text == BranchLabel(key)), Is.True);
                Assert.That(File.ReadAllText(path), Does.Contain("_key: " + (int)key));
            }
            finally
            {
                window.Close();
                provider.OnDeactivate();
                Undo.ClearUndo(hierarchy ? (Object)HierarchySettings.instance : Project.ProjectSettings.instance);
                if (saved == null) File.Delete(path);
                else File.WriteAllBytes(path, saved);
            }
        }

        [UnityTest]
        public IEnumerator ClassicHierarchyTargetsHoveredThenSelectedRows()
        {
            var root = BuildHierarchy();
            var pilot = root.transform.Find("Pilot").gameObject;
            var window = (EditorWindow)ScriptableObject.CreateInstance(ClassicTreeAdapter.HierarchyWindowType);
            var previous = Selection.activeObject;
            try
            {
                window.ShowUtility();
                Selection.activeGameObject = root;
                yield return Capture(window, "classic-before", 520);
                var tree = ClassicTreeAdapter.GetHierarchyTree(window);
                var state = (TreeState)tree.GetType().GetProperty("state", Flags).GetValue(tree);
                var gui = tree.GetType().GetProperty("gui", Flags).GetValue(tree);
                var width = gui.GetType().GetField("k_IconWidth", Flags);
                object original = width.GetValue(gui);
                HierarchySettings.instance._hideLeadingIcons = true;
                HierarchySettings.instance.Refresh();
                yield return Capture(window, "classic-hidden", 520);
                Assert.That(width.GetValue(gui), Is.EqualTo(0f));
                HierarchySettings.instance._hideLeadingIcons = false;
                HierarchySettings.instance.Refresh();
                Assert.That(width.GetValue(gui), Is.EqualTo(original));
                SendKey(window, KeyCode.E);
                yield return null;
                Assert.That(state.expandedIDs.Contains(Id(root)), Is.True, "E must expand the selected object.");
                SendKey(window, KeyCode.E);
                yield return null;
                Assert.That(state.expandedIDs.Contains(Id(root)), Is.False);
                SendKey(window, KeyCode.E);
                yield return Capture(window, "classic-expanded", 520);
                Assert.That(state.expandedIDs.Contains(Id(root)), Is.True);
                Vector2? hover = null;
                Vector2? leafPoint = null;
                var leaf = root.transform.Find("Landing Light").gameObject;
#if UNITY_6000_4_OR_NEWER
                void Record(EntityId id, Rect area)
#else
                void Record(int id, Rect area)
#endif
                {
                    if (id.Equals(Id(pilot)))
                        hover = GUIUtility.GUIToScreenPoint(area.center) - window.position.position;
                    if (id.Equals(Id(leaf)))
                        leafPoint = GUIUtility.GUIToScreenPoint(area.center) - window.position.position;
                }
#if UNITY_6000_4_OR_NEWER
                EditorApplication.hierarchyWindowItemByEntityIdOnGUI += Record;
#else
                EditorApplication.hierarchyWindowItemOnGUI += Record;
#endif
                try
                {
                    yield return Capture(window, "classic-target", 520);
                }
                finally
                {
#if UNITY_6000_4_OR_NEWER
                    EditorApplication.hierarchyWindowItemByEntityIdOnGUI -= Record;
#else
                    EditorApplication.hierarchyWindowItemOnGUI -= Record;
#endif
                }
                Assert.That(hover.HasValue, Is.True);
                Assert.That(leafPoint.HasValue, Is.True);
                ExecuteAt(window, KeyCode.E, 0, MovePointer(window, leafPoint.Value));
                Assert.That(state.expandedIDs.Contains(Id(root)), Is.False);
                SendKey(window, KeyCode.E);
                yield return null;
                ExecuteAt(window, KeyCode.E, 0, MovePointer(window, hover.Value));
                Assert.That(state.expandedIDs.Contains(Id(pilot)), Is.True);
                Assert.That(state.expandedIDs.Contains(Id(root)), Is.True);
                SendKey(window, KeyCode.E);
                yield return null;
                Assert.That(state.expandedIDs.Contains(Id(root)), Is.False);
                Assert.That(state.expandedIDs.Contains(Id(pilot)), Is.True);
                SendKey(window, KeyCode.E, ActionKey);
                yield return Capture(window, "classic-branch", 520);
                Assert.That(state.expandedIDs.Contains(Id(root)), Is.True);
                Assert.That(state.expandedIDs.Contains(Id(pilot)), Is.True);
                SendKey(window, KeyCode.E, ActionKey);
                Assert.That(state.expandedIDs.Contains(Id(root)), Is.False);
                Assert.That(state.expandedIDs.Contains(Id(pilot)), Is.False);

                CheckBranchCombinations(window, HierarchySettings.instance._shortcuts,
                    () => state.expandedIDs.Contains(Id(pilot)));

                // 模拟 Unity 替换序列化对象引用，窗口不能继续持有旧键位。
                var options = HierarchySettings.instance;
                options._shortcuts = new TreeShortcuts { _toggle = new TreeShortcuts.Binding { _key = KeyCode.K } };
                SendKey(window, KeyCode.E);
                Assert.That(state.expandedIDs.Contains(Id(root)), Is.False);
                SendKey(window, KeyCode.K, ActionKey);
                Assert.That(state.expandedIDs.Contains(Id(pilot)), Is.True);
                options._shortcuts._enabled = false;
                options.Refresh();
                SendKey(window, KeyCode.K);
                Assert.That(state.expandedIDs.Contains(Id(root)), Is.True);
            }
            finally
            {
                Selection.activeObject = previous;
                window.Close();
                Object.DestroyImmediate(root);
            }
        }

        [UnityTest]
        public IEnumerator ProjectShortcutsWorkInBothLayouts()
        {
            var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.ProjectBrowser", true);
            var window = (EditorWindow)ScriptableObject.CreateInstance(type);
            string guid = AssetDatabase.CreateFolder("Assets", "EP-Shortcut-" + Guid.NewGuid().ToString("N"));
            string parent = AssetDatabase.GUIDToAssetPath(guid);
            var previous = Selection.activeObject;
            try
            {
                AssetDatabase.CreateFolder(parent, "Nested");
                AssetDatabase.CreateFolder(parent + "/Nested", "Child");
                var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(parent);
                var nested = AssetDatabase.LoadAssetAtPath<DefaultAsset>(parent + "/Nested");
                var mode = type.GetMethod("SetViewMode", Flags);
                window.ShowUtility();
                yield return null;
                foreach (int layout in new[] { 0, 1 })
                {
                    mode.Invoke(window, new[] { Enum.ToObject(mode.GetParameters()[0].ParameterType, layout) });
                    yield return null;
                    Selection.activeObject = folder;
                    type.GetMethod("FrameObject", Flags).Invoke(window, new object[] { Id(nested), false });
                    Vector2? point = null;
                    void Record(string item, Rect rect)
                    {
                        if (guid == item && rect.height <= 24f)
                            point = GUIUtility.GUIToScreenPoint(rect.center) - window.position.position;
                    }
                    EditorApplication.projectWindowItemOnGUI += Record;
                    try
                    {
                        yield return Capture(window, "project-shortcuts-" + layout, 730);
                    }
                    finally
                    {
                        EditorApplication.projectWindowItemOnGUI -= Record;
                    }
                    Assert.That(point.HasValue, Is.True);
                    var hovered = MovePointer(window, point.Value);
                    var field = layout == 0 ? "m_AssetTreeState" : "m_FolderTreeState";
                    var state = (TreeState)type.GetField(field, Flags).GetValue(window);
                    bool wasExpanded = state.expandedIDs.Contains(Id(folder));
                    ExecuteAt(window, KeyCode.E, 0, hovered);
                    Assert.That(state.expandedIDs.Contains(Id(folder)), Is.EqualTo(!wasExpanded));
                    if (!wasExpanded) ExecuteAt(window, KeyCode.E, 0, hovered);
                    Assert.That(state.expandedIDs.Contains(Id(folder)), Is.False);
                    ExecuteAt(window, KeyCode.E, ActionKey, hovered);
                    yield return null;
                    Assert.That(state.expandedIDs.Contains(Id(folder)), Is.True);
                    Assert.That(state.expandedIDs.Contains(Id(nested)), Is.True);
                    window.Focus();
                    state.selectedIDs.Clear();
                    state.selectedIDs.Add(Id(folder));
                    state.lastClickedID = Id(folder);
                    SendKey(window, KeyCode.E);
                    Assert.That(state.expandedIDs.Contains(Id(folder)), Is.False, $"Selected folder in mode {layout}");
                    Assert.That(state.expandedIDs.Contains(Id(nested)), Is.True);
                    SendKey(window, KeyCode.E);
                    Assert.That(state.expandedIDs.Contains(Id(folder)), Is.True);
                    SendKey(window, KeyCode.E, ActionKey);
                    yield return null;
                    Assert.That(state.expandedIDs.Contains(Id(nested)), Is.False);
                    CheckBranchCombinations(window, Project.ProjectSettings.instance._shortcuts,
                        () => state.expandedIDs.Contains(Id(nested)));
                    SendKey(window, KeyCode.E, ActionKey);
                    yield return null;
                    Assert.That(state.expandedIDs.Contains(Id(nested)), Is.True);
                }
            }
            finally
            {
                window.Close();
                Selection.activeObject = previous;
                AssetDatabase.DeleteAsset(parent);
            }
        }

#if UNITY_6000_5_OR_NEWER
        [UnityTest]
        public IEnumerator ToolkitShortcutsAndNativeStripes()
        {
            var root = BuildHierarchy();
            var window = ScriptableObject.CreateInstance<HierarchyWindow>();
            var previous = Selection.activeObject;
            try
            {
                window.ShowUtility();
                yield return Capture(window, "native-stripes", 520);
                var view = window.View;
                HierarchyViewItem Row(GameObject target) => window.rootVisualElement.Query<HierarchyViewItem>()
                    .ToList().Single(item => item.Handler is HierarchyGameObjectHandler handler &&
                        handler.GetGameObject(item.Node) == target);
                Selection.activeGameObject = root;
                yield return null;
                window.Focus();
                var node = Row(root).Node;
                view.SetSelection(node);
                Assert.That(EditorWindow.focusedWindow, Is.SameAs(window));
                Assert.That(view.IsSelected(node), Is.True);
                Assert.That(view.IsExpanded(node), Is.False);
                SendKey(window, KeyCode.E);
                Assert.That(view.IsExpanded(node), Is.True, "E must expand the selected object.");
                yield return Capture(window, "native-expanded", 520);
                Assert.That(view.IsExpanded(node), Is.True);
                var pilot = Row(root.transform.Find("Pilot").gameObject);
                var child = pilot.Node;
                var hover = window.rootVisualElement.WorldToLocal(pilot.Name.worldBound.center);
                ExecuteAt(window, KeyCode.E, 0, MovePointer(window, hover));
                Assert.That(view.IsExpanded(child), Is.True);
                yield return null;
                var leaf = Row(root.transform.Find("Landing Light").gameObject);
                var leafPoint = window.rootVisualElement.WorldToLocal(leaf.Name.worldBound.center);
                ExecuteAt(window, KeyCode.E, ActionKey, MovePointer(window, leafPoint));
                Assert.That(view.IsExpanded(child), Is.False);
                Assert.That(view.IsExpanded(node), Is.False);
                SendKey(window, KeyCode.E, ActionKey);
                yield return Capture(window, "native-branch", 520);
                Assert.That(view.IsExpanded(child), Is.True);
                HierarchySettings.instance._tintToolkitRows = true;
                HierarchySettings.instance.Refresh();
                yield return Capture(window, "tinted-stripes", 520);
                SendKey(window, KeyCode.E, ActionKey);
                yield return Capture(window, "native-collapsed", 520);
                Assert.That(view.IsExpanded(node), Is.False);
                CheckBranchCombinations(window, HierarchySettings.instance._shortcuts, () => view.IsExpanded(child));
                window.SetSearchText("Pilot");
                yield return null;
                var expand = new Event
                {
                    type = EventType.KeyDown, keyCode = KeyCode.E, modifiers = ActionKey
                };
                Assert.That(TreeShortcutRouter.TryExecute(window, null, expand), Is.False);
            }
            finally
            {
                window.Close();
                Selection.activeObject = previous;
                Object.DestroyImmediate(root);
            }
        }
#endif
    }
}
