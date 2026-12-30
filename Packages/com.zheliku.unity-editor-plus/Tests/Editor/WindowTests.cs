using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
#if UNITY_6000_5_OR_NEWER
using Unity.Hierarchy;
using Unity.Hierarchy.Editor;
#endif

using UnityEditorPlus.Editor.Hierarchy;
using UnityEditorPlus.Editor.FolderStyles;
using UnityEditorPlus.Editor.Inspector;
using UnityEditorPlus.Editor.Project;

namespace UnityEditorPlus.Editor.Tests
{
    public sealed class WindowTests : EditorTestFixture
    {
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static |
                                           BindingFlags.Instance | BindingFlags.FlattenHierarchy;

        private const string LongName =
            "Gantry Crane · Oversized Load Control Station · North Terminal Dock 03 · Emergency Stop";

        // 让第一条竖线穿过多个不同深度的行，检查整段连续性和末尾收笔。
        [UnityTest]
        public IEnumerator ClassicGuidesStayUnderTheParentArrow()
        {
            var window = (EditorWindow)ScriptableObject.CreateInstance(ClassicTreeAdapter.HierarchyWindowType);
            yield return CheckDeepGuides(window);
        }

#if UNITY_6000_5_OR_NEWER
        [UnityTest]
        public IEnumerator ToolkitGuidesStayUnderTheParentArrow()
        {
            // 关闭再打开窗口会复用名称单元格，但它的行容器会换掉。
            yield return CheckDeepGuides(ScriptableObject.CreateInstance<HierarchyWindow>());
            yield return CheckDeepGuides(ScriptableObject.CreateInstance<HierarchyWindow>());
        }
#endif

        private static IEnumerator CheckDeepGuides(EditorWindow window)
        {
            var root = new GameObject("Row C");
            var lineColor = GeneralSettings.instance._lineColor;
            try
            {
                Transform parent = root.transform;
                foreach (string name in new[] { "Turbine C1", "Rotor C1", "Blade 1", "Airfoil" })
                {
                    var child = new GameObject(name);
                    child.transform.SetParent(parent);
                    parent = child.transform;
                }
                new GameObject("Turbine C2").transform.SetParent(root.transform);
                GeneralSettings.instance._lineColor = Color.magenta;
                window.ShowUtility();
                yield return null;

#if UNITY_6000_5_OR_NEWER
                if (window is HierarchyWindow toolkit)
                {
                    yield return Capture(window, "toolkit-guides-closed", 420);
                    var row = toolkit.rootVisualElement.Query<HierarchyViewItem>().ToList()
                        .Single(item => item.Handler is HierarchyGameObjectHandler handler &&
                            handler.GetGameObject(item.Node) == root);
                    toolkit.View.ExpandRecursive(row.Node, HierarchyTraversalDirection.Children);
                }
                else
#endif
                {
#if UNITY_6000_4_OR_NEWER
                    object id = root.GetEntityId();
#else
                    object id = root.GetInstanceID();
#endif
                    window.GetType().GetMethod("SetExpandedRecursive", Flags).Invoke(window, new[] { id, true });
                }

                yield return Capture(window, window.GetType().Name + "-guides", 420);
                var image = ProbeWindow.ReadWindowPixels(window);
                try
                {
                    // 四个完整子行加末行的上半段。允许上下两端各一像素的取整差异。
                    int expected = Mathf.RoundToInt(4.5f * 16f * EditorGUIUtility.pixelsPerPoint);
                    Assert.That(LongestGuide(image), Is.EqualTo(expected).Within(2));
                }
                finally
                {
                    Object.DestroyImmediate(image);
                }
            }
            finally
            {
                GeneralSettings.instance._lineColor = lineColor;
                window.Close();
                Object.DestroyImmediate(root);
            }
        }

        private static int LongestGuide(Texture2D image)
        {
            var pixels = image.GetPixels32();
            int longest = 0;
            for (int x = 0; x < image.width; x++)
            {
                int run = 0;
                for (int i = x; i < pixels.Length; i += image.width)
                {
                    var pixel = pixels[i];
                    run = pixel.r > 220 && pixel.g < 32 && pixel.b > 220 ? run + 1 : 0;
                    longest = Mathf.Max(longest, run);
                }
            }
            return longest;
        }

        /// <summary>
        /// 点击真实窗口的物体开关和第二个同类型组件。
        /// </summary>
        /// <returns>编辑器测试步骤。</returns>
        [UnityTest]
        public IEnumerator ClassicWindowShowsComponentsAndActivationIsUndoable()
        {
            var root = BuildHierarchy();
            root.name = LongName;
            var cargo = root.transform.Find("Cargo").gameObject;
            cargo.name = "集装箱装卸系统控制台与起重设备运行状态指示灯组（北侧）";
            root.transform.Find("Pilot").gameObject.name = LongName + " (Auxiliary)";
            var previous = Selection.activeObject;
            var window = (EditorWindow)ScriptableObject.CreateInstance(
                typeof(EditorWindow).Assembly.GetType("UnityEditor.SceneHierarchyWindow", true)
            );
            try
            {
                window.ShowUtility();
                yield return null;
#if UNITY_6000_4_OR_NEWER
                object id = root.GetEntityId();
#else
                object id = root.GetInstanceID();
#endif
                window.GetType().GetMethod("SetExpandedRecursive", Flags).Invoke(window, new[] { id, true });
                HierarchyEnhancement.Configure(true);
                HierarchyEnhancement.Configure(true);
                foreach (int width in new[] { 520, 265 })
                {
                    yield return Capture(window, "hierarchy", width);
                    Assert.That(ClassicHierarchyAdapter.CachedNameCount, Is.Positive);
                }

                Selection.activeGameObject = root;
                yield return Capture(window, "classic-long-selected", 320);
                HierarchySettings.instance._hideLeadingIcons = true;
                HierarchySettings.instance.Refresh();
                yield return Capture(window, "classic-long-hidden", 320);
                HierarchySettings.instance._hideLeadingIcons = false;
                HierarchySettings.instance.Refresh();

                Vector2 point = default;
#if UNITY_6000_4_OR_NEWER
                void Record(EntityId row, Rect area)
#else
                void Record(int row, Rect area)
#endif
                {
                    if (row.Equals(id))
                    {
                        point = GUIUtility.GUIToScreenPoint(new Vector2(area.xMax - 9f, area.center.y)) -
                                window.position.position;
                    }
                }

#if UNITY_6000_4_OR_NEWER
                EditorApplication.hierarchyWindowItemByEntityIdOnGUI += Record;
#else
                EditorApplication.hierarchyWindowItemOnGUI += Record;
#endif
                try
                {
                    yield return Capture(window, "classic-long", 300);
                }
                finally
                {
#if UNITY_6000_4_OR_NEWER
                    EditorApplication.hierarchyWindowItemByEntityIdOnGUI -= Record;
#else
                    EditorApplication.hierarchyWindowItemOnGUI -= Record;
#endif
                }

                Assert.That(point, Is.Not.EqualTo(Vector2.zero));
                Click(window, new Vector2(103f, point.y));
                yield return Capture(window, "classic-long-focused", 300);
                Click(window, point);
                Undo.FlushUndoRecordObjects();
                Assert.That(root.activeSelf, Is.False);
                Undo.PerformUndo();
                Assert.That(root.activeSelf, Is.True);
                var editorType = typeof(EditorWindow).Assembly.GetType("UnityEditor.PropertyEditor", true);
                var existing = Resources.FindObjectsOfTypeAll(editorType);
                Click(window, point - new Vector2(17f, 0));
                yield return null;
                var inspector = Resources.FindObjectsOfTypeAll(editorType).Except(existing).Cast<EditorWindow>()
                    .Single();
                try
                {
                    Assert.That(
                        editorType.GetMethod("GetInspectedObject", Flags).Invoke(inspector, null),
                        Is.SameAs(root.GetComponents<BoxCollider>()[1])
                    );
                }
                finally
                {
                    inspector.Close();
                }

                HierarchyEnhancement.Configure(false);
                window.Repaint();
                yield return null;
                Assert.That(ClassicHierarchyAdapter.CachedNameCount, Is.Zero);
            }
            finally
            {
                Selection.activeObject = previous;
                window.Close();
                Object.DestroyImmediate(root);
            }
        }

        private static void Click(EditorWindow window, Vector2 point)
        {
            window.SendEvent(
                new Event { type = EventType.MouseDown, mousePosition = point, button = 0, clickCount = 1 }
            );
            window.SendEvent(new Event { type = EventType.MouseUp, mousePosition = point, button = 0, clickCount = 1 });
        }

#if UNITY_6000_5_OR_NEWER
        private static GameObject GetRowTarget(IMGUIContainer controls)
        {
            var item = controls.GetFirstAncestorOfType<HierarchyViewItem>();
            return ((HierarchyGameObjectHandler)item.Handler).GetGameObject(item.Node);
        }

        [UnityTest]
        public IEnumerator ToolkitLongNameSharesSpaceWithEveryRequestedIcon()
        {
            var root = BuildHierarchy();
            root.name = LongName;
            root.transform.Find("Cargo").gameObject.name = "集装箱装卸系统控制台与起重设备运行状态指示灯组（北侧）";
            var window = ScriptableObject.CreateInstance<HierarchyWindow>();
            try
            {
                window.ShowUtility();
                yield return Capture(window, "toolkit-long", 520);
                IMGUIContainer Controls() => window.rootVisualElement
                    .Query<IMGUIContainer>("editorplus-hierarchy-components").ToList()
                    .Single(control => GetRowTarget(control) == root);
                var item = Controls().GetFirstAncestorOfType<HierarchyViewItem>();
                window.View.Expand(item.Node);
                foreach (int width in new[] { 320, 240, 520 })
                {
                    yield return Capture(window, "toolkit-long", width);
                    var controls = Controls();
                    var row = controls.GetFirstAncestorOfType<HierarchyViewItem>();
                    var name = row.Name;
                    // Active、Tag 等列也会占用窗口宽度，只按名称列实际剩余空间判断。
                    float available = row.worldBound.xMax - name.worldBound.x;
                    int slots = Mathf.FloorToInt(controls.contentRect.width / HierarchyDrawer.SlotWidth);
                    int requested = HierarchyDrawer.GetRequestedSlotCount(root);
                    float fullWidth = 72f + 8f + requested * HierarchyDrawer.SlotWidth;
                    if (available >= fullWidth) Assert.That(slots, Is.EqualTo(requested));
                    else Assert.That(slots, Is.GreaterThanOrEqualTo(3));
                    Assert.That(name.isElided, Is.True);
                    Assert.That(name.tooltip, Is.EqualTo(LongName));
                    Assert.That(name.worldBound.xMax, Is.LessThanOrEqualTo(controls.worldBound.xMin + 1f));
                    Assert.That(name.worldBound.width, Is.GreaterThan(35));
                }
                var active = Controls();
                Click(window, new Vector2(active.worldBound.xMax - 9f, active.worldBound.center.y));
                Undo.FlushUndoRecordObjects();
                Assert.That(root.activeSelf, Is.False);
                Undo.PerformUndo();
                Assert.That(root.activeSelf, Is.True);
            }
            finally
            {
                window.Close();
                Object.DestroyImmediate(root);
            }
        }

        [UnityTest]
        public IEnumerator ToolkitLeadingIconsReleaseSpaceAndRestoreOnDisable()
        {
            var root = BuildHierarchy();
            var window = ScriptableObject.CreateInstance<HierarchyWindow>();
            var settings = HierarchySettings.instance;
            HierarchyViewItem FindRow(GameObject target) =>
                window.rootVisualElement.Query<HierarchyViewItem>().ToList().Single(item =>
                    item.Handler is HierarchyGameObjectHandler handler && handler.GetGameObject(item.Node) == target);
            try
            {
                window.ShowUtility();
                yield return Capture(window, "leading-default", 520);
                var row = FindRow(root);
                window.View.ViewModel.SetFlagsRecursive(row.Node, HierarchyNodeFlags.Expanded,
                    HierarchyTraversalDirection.Children);
                yield return Capture(window, "leading-default", 520);
                row = FindRow(root);
                float nameStart = row.Name.worldBound.x;
                float iconWidth = row.Icon.worldBound.width;
                float arrowStart = row.Toggle.worldBound.x;
                var iconDisplay = row.Icon.style.display;
                var overlayDisplay = row.OverlayIcon.style.display;
                Assert.That(iconWidth, Is.Positive);
                Assert.That(settings._hideLeadingIcons, Is.False);

                settings._hideLeadingIcons = true;
                settings.Refresh();
                settings.Refresh();
                yield return Capture(window, "leading-hidden", 520);
                row = FindRow(root);
                Assert.That(row.Icon.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                Assert.That(row.OverlayIcon.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                Assert.That(row.Name.worldBound.x, Is.LessThanOrEqualTo(nameStart - iconWidth + 1f));
                Assert.That(row.Toggle.worldBound.x, Is.EqualTo(arrowStart).Within(1f));
                var controls = row.Q<IMGUIContainer>("editorplus-hierarchy-components");
                Assert.That(controls.contentRect.width, Is.GreaterThan(4 * HierarchyDrawer.SlotWidth));
                var scene = window.rootVisualElement.Query<HierarchyViewItem>().ToList()
                    .First(item => item.Handler != null && item.Handler is not HierarchyGameObjectHandler);
                Assert.That(scene.Icon.resolvedStyle.display, Is.Not.EqualTo(DisplayStyle.None));

                window.SetSearchText("Pilot");
                yield return Capture(window, "leading-filtered", 265);
                var pilot = root.transform.Find("Pilot").gameObject;
                Assert.That(FindRow(pilot).Icon.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                window.SetSearchText("");
                yield return Capture(window, "leading-narrow", 265);
                settings._components = settings._activeToggle = false;
                settings._treeLines = settings._alternateRows = settings._separators = false;
                settings.Refresh();
                yield return Capture(window, "leading-only", 520);
                Assert.That(FindRow(root).Icon.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));

                settings._enabled = false;
                settings.Refresh();
                yield return Capture(window, "leading-disabled", 520);
                row = FindRow(root);
                Assert.That(row.Icon.style.display, Is.EqualTo(iconDisplay));
                Assert.That(row.OverlayIcon.style.display, Is.EqualTo(overlayDisplay));
                Assert.That(row.Name.worldBound.x, Is.EqualTo(nameStart).Within(1f));

                settings.ResetValues();
                settings.Refresh();
                yield return Capture(window, "leading-restored", 520);
                Assert.That(FindRow(root).Icon.resolvedStyle.display, Is.Not.EqualTo(DisplayStyle.None));
                Assert.That(FindRow(root).Name.worldBound.x, Is.EqualTo(nameStart).Within(1f));
            }
            finally
            {
                window.Close();
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// 检查新版窗口筛选和重绑后的点击目标。
        /// </summary>
        /// <returns>编辑器测试步骤。</returns>
        [UnityTest]
        public IEnumerator ToolkitRowsFollowFilteringAndSettings()
        {
            GameObject root = BuildHierarchy();
            var window = ScriptableObject.CreateInstance<HierarchyWindow>();
            try
            {
                window.ShowUtility();
                yield return Capture(window, "toolkit", 520);
                var controls = window.rootVisualElement.Query<IMGUIContainer>("editorplus-hierarchy-components");
                Assert.That(controls.ToList(), Is.Not.Empty);
                var first = controls.ToList().First(row => GetRowTarget(row) == root)
                    .GetFirstAncestorOfType<HierarchyViewItem>();
                window.View.ViewModel.SetFlagsRecursive(first.Node, HierarchyNodeFlags.Expanded,
                    HierarchyTraversalDirection.Children);
                yield return Capture(window, "toolkit", 520);
                var objects = root.GetComponentsInChildren<Transform>().Select(t => t.gameObject).ToArray();
                var bound = controls.ToList().Select(GetRowTarget).Where(objects.Contains);
                Assert.That(bound, Is.EquivalentTo(objects));
                var cameraObject = root.transform.Find("Pilot/Camera").gameObject;
                var camera = controls.ToList().Single(row => GetRowTarget(row) == cameraObject);
                Assert.That(Mathf.FloorToInt(camera.contentRect.width / HierarchyDrawer.SlotWidth), Is.EqualTo(3));
                cameraObject.AddComponent<AudioListener>();
                yield return Capture(window, "toolkit-added", 520);
                camera = controls.ToList().Single(row => GetRowTarget(row) == cameraObject);
                Assert.That(Mathf.FloorToInt(camera.contentRect.width / HierarchyDrawer.SlotWidth), Is.EqualTo(4));

                var settings = HierarchySettings.instance;
                settings._maxIcons = 1;
                settings.Refresh();
                yield return Capture(window, "toolkit-limited", 520);
                Assert.That(Mathf.FloorToInt(camera.contentRect.width / HierarchyDrawer.SlotWidth), Is.EqualTo(2));
                settings._components = settings._activeToggle = false;
                settings.Refresh();
                Assert.That(controls.ToList(), Is.Empty);
                settings.ResetValues();
                settings.Refresh();
                window.SetSearchText("Pilot");
                yield return Capture(window, "toolkit-filter", 265);
                Assert.That(controls.ToList(), Is.Not.Empty);
                var pilot = root.transform.Find("Pilot").gameObject;
                var buttons = controls.ToList().Single(row => GetRowTarget(row) == pilot);
                Click(window, new Vector2(buttons.worldBound.xMax - 9, buttons.worldBound.center.y));
                Undo.FlushUndoRecordObjects();
                Assert.That(root.transform.Find("Pilot").gameObject.activeSelf, Is.False);
                Assert.That(root.activeSelf, Is.True);
                Undo.PerformUndo();
                foreach (var item in window.rootVisualElement.Query<HierarchyViewItem>().ToList())
                {
                    Assert.That(item.Query<IMGUIContainer>("editorplus-hierarchy-components").ToList().Count,
                        Is.LessThanOrEqualTo(1));
                }

                HierarchyEnhancement.Configure(false);
                Assert.That(controls.ToList(), Is.Empty);
                HierarchyEnhancement.Configure(true);
                HierarchyEnhancement.Configure(true);
                yield return null;
                Assert.That(controls.ToList(), Is.Not.Empty);
                window.SetSearchText("");
                yield return Capture(window, "toolkit", 265);
            }
            finally
            {
                window.Close();
                Object.DestroyImmediate(root);
            }
        }
#endif

        /// <summary>
        /// 检查项目列表与网格共用图标和失效规则。
        /// </summary>
        /// <returns>编辑器测试步骤。</returns>
        [UnityTest]
        public IEnumerator ProjectWindowRespectsTogglesAndGrid()
        {
            var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.ProjectBrowser", true);
            var window = (EditorWindow)ScriptableObject.CreateInstance(type);
            InspectorEnhancement.Configure(false);
            try
            {
                window.ShowUtility();
                yield return null;
                var mode = type.GetMethod("SetViewMode", Flags);
                var argument = mode.GetParameters()[0].ParameterType;
                mode.Invoke(window, new[] { Enum.ToObject(argument, 0) });
                ProjectEnhancement.Configure(true);
                foreach (int width in new[] { 515, 280 })
                {
                    yield return Capture(window, "project", width);
                    Assert.That(FolderStyleResolver.CachedEntryCount, Is.GreaterThan(0));
                }

                const string samplePath = "Assets/Scripts/Gameplay";
                bool hasSample = AssetDatabase.IsValidFolder(samplePath);
                string childPath = hasSample ? samplePath : EditorFolder + "/FolderStyles";
                var directory = AssetDatabase.LoadAssetAtPath<DefaultAsset>(childPath);
                Assert.That(directory, Is.Not.Null);
#if UNITY_6000_3_OR_NEWER
                object id = directory.GetEntityId();
#else
                object id = directory.GetInstanceID();
#endif
                type.GetMethod("FrameObject", Flags).Invoke(window, new[] { id, false });
                string parentPath = hasSample ? "Assets/Scripts" : EditorFolder;
                string parent = AssetDatabase.AssetPathToGUID(parentPath);
                var parentInfo = new FolderInfo(parentPath);
                bool expanded = false;
                void CheckParent(string guid, Rect rect)
                {
                    if (guid == parent && Event.current.type == EventType.Repaint)
                    {
                        expanded |= ProjectWindowAdapter.IsExpanded(parentInfo.Id);
                    }
                }

                EditorApplication.projectWindowItemOnGUI += CheckParent;
                try
                {
                    yield return Capture(window, "project-expanded", 345);
                    Assert.That(FolderStyleResolver.TryGetCachedEntry(parent, out _), Is.True);
                    Assert.That(expanded, Is.True, "Framing the child must show an open parent folder.");
                }
                finally
                {
                    EditorApplication.projectWindowItemOnGUI -= CheckParent;
                }

                mode.Invoke(window, new[] { Enum.ToObject(argument, 1) });
                yield return null;
                var area = type.GetField("m_ListArea", Flags).GetValue(window);
                var size = area.GetType().GetProperty("gridSize", Flags);
                object original = size.GetValue(area);
                try
                {
                    size.SetValue(area, 64);
                    yield return Capture(window, "project-grid", 730);
                }
                finally
                {
                    size.SetValue(area, original);
                }
                ProjectEnhancement.Configure(false);
                window.Repaint();
                yield return null;
                Assert.That(FolderStyleResolver.CachedEntryCount, Is.Zero);
            }
            finally
            {
                window.Close();
            }
        }

        /// <summary>
        /// 核对原生 Inspector 的目录图标与项目窗口共用规则，普通文件不画目录标记。
        /// </summary>
        /// <returns>打开真实的独立属性窗口并抓取标题。</returns>
        [UnityTest]
        public IEnumerator InspectorUsesFolderStylesWithProjectDisabled()
        {
            var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.PropertyEditor", true);
            var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(EditorFolder);
            Assert.That(folder, Is.Not.Null);
            var previous = Resources.FindObjectsOfTypeAll(type);
            EditorUtility.OpenPropertyEditor(folder);
            yield return null;
            var inspector = Resources.FindObjectsOfTypeAll(type).Except(previous).Cast<EditorWindow>().Single();
            ProjectEnhancement.Configure(false);
            try
            {
                FolderStyleResolver.Invalidate();
                string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(folder));
                foreach (int width in new[] { 540, 280 })
                {
                    InspectorEnhancement.Configure(true);
                    yield return Capture(inspector, "folder-inspector", width);
                    Assert.That(FolderStyleResolver.TryGetCachedEntry(guid, out _), Is.True);
                }

                var other = AssetDatabase.LoadAssetAtPath<DefaultAsset>(
                    EditorFolder + "/FolderStyles"
                );
                var single = UnityEditor.Editor.CreateEditor(folder);
                var multi = UnityEditor.Editor.CreateEditor(new Object[] { folder, other });
                var file = UnityEditor.Editor.CreateEditor(
                    AssetDatabase.LoadMainAssetAtPath(
                        EditorFolder + "/FolderStyles/Icons/Editor.png"
                    )
                );

                var probe = ScriptableObject.CreateInstance<ProbeWindow>();
                try
                {
                    probe.Draw = () =>
                    {
                        if (Event.current.type == EventType.Repaint)
                        {
                            InspectorEnhancement.DrawFolderHeader(single);
                            Assert.That(FolderStyleResolver.TryGetCachedEntry(guid, out _), Is.True);
                            FolderStyleResolver.Invalidate();
                            InspectorEnhancement.DrawFolderHeader(multi);
                            InspectorEnhancement.DrawFolderHeader(file);
                            Assert.That(FolderStyleResolver.CachedEntryCount, Is.Zero);
                        }
                    };
                    probe.ShowUtility();
                    yield return null;
                    probe.SendEvent(new Event { type = EventType.Repaint });
                    Assert.That(probe.Failure, Is.Null);
                }
                finally
                {
                    probe.Close();
                    Object.DestroyImmediate(single);
                    Object.DestroyImmediate(multi);
                    Object.DestroyImmediate(file);
                }

                var options = InspectorSettings.instance;
                bool colors = options._folderColors;
                bool icons = options._folderIcons;
                try
                {
                    options._folderColors = false;
                    options._folderIcons = true;
                    InspectorEnhancement.Configure(true);
                    yield return Capture(inspector, "folder-badge", 280);
                    options._folderColors = true;
                    options._folderIcons = false;
                    InspectorEnhancement.Configure(true);
                    yield return Capture(inspector, "folder-color", 280);
                }
                finally
                {
                    options._folderColors = colors;
                    options._folderIcons = icons;
                }
                InspectorEnhancement.Configure(false);
                yield return Capture(inspector, "folder-native", 280);
                Assert.That(FolderStyleResolver.CachedEntryCount, Is.Zero);
            }
            finally
            {
                inspector.Close();
            }
        }

        /// <summary>
        /// 在同一 Unity 设置窗口中切换原生音频页和插件页，核对其他页面的控件间距。
        /// </summary>
        /// <returns>真实设置窗口的切换和布局记录。</returns>
        [UnityTest]
        public IEnumerator OtherSettingsKeepTheirSpacing()
        {
            using var data = new SerializedObject(FolderStyleSettings.instance);
            using var folders = data.FindProperty(nameof(FolderStyleSettings._folders));
            using var first = folders.GetArrayElementAtIndex(0);
            bool wasExpanded = first.isExpanded;
            EditorWindow window = null;
            try
            {
                first.isExpanded = true;
                window = SettingsService.OpenProjectSettings(SettingsPaths.Styles);
                yield return null;
                SettingsService.OpenProjectSettings("Project/Audio");
                yield return Capture(window, "audio-before", 910);
                foreach (string page in new[] { "", "/Hierarchy", "/Project", "/Inspector", "/Folder Styles" })
                {
                    SettingsService.OpenProjectSettings(SettingsPaths.Root + page);
                    string id = "settings" + page.Replace("/", "-").Replace(" ", "");
                    yield return Capture(window, id, 910);
                    if (page == "/Hierarchy" || page == "/Folder Styles")
                    {
                        yield return Capture(window, id, 650);
                    }
                    if (page == "" || page == "/Hierarchy")
                    {
                        yield return Capture(window, id, 1400);
                    }
                }
                SettingsService.OpenProjectSettings("Project/Audio");
                yield return Capture(window, "audio-after", 910);
                string directory = Environment.GetEnvironmentVariable("EDITORPLUS_CAPTURE");
                if (!string.IsNullOrEmpty(directory))
                {
                    var image = new Texture2D(2, 2);
                    try
                    {
                        // 搜索框的焦点和光标会闪动，只对照工具栏下方的导航树和全部设置项。
                        int toolbar = Mathf.CeilToInt(22 * EditorGUIUtility.pixelsPerPoint);
                        image.LoadImage(File.ReadAllBytes(Path.Combine(directory, "audio-before-910.png")));
                        int width = image.width;
                        int height = image.height;
                        var before = image.GetPixels32();
                        image.LoadImage(File.ReadAllBytes(Path.Combine(directory, "audio-after-910.png")));
                        Assert.That(image.width, Is.EqualTo(width));
                        Assert.That(image.height, Is.EqualTo(height));
                        var after = image.GetPixels32();
                        int pixels = width * (height - toolbar);
                        for (int i = 0; i < pixels; i++)
                        {
                            if (!before[i].Equals(after[i]))
                            {
                                Assert.Fail($"Audio settings changed at ({i % width}, {height - 1 - i / width}).");
                            }
                        }
                    }
                    finally
                    {
                        Object.DestroyImmediate(image);
                    }
                }
            }
            finally
            {
                first.isExpanded = wasExpanded;
                if (window != null) window.Close();
            }
        }
    }
}
