using UnityEditor;
using UnityEngine;
#if UNITY_6000_4_OR_NEWER
using RowId = UnityEngine.EntityId;
#else
using RowId = System.Int32;
#endif

namespace UnityEditorPlus.Editor.Hierarchy
{
#if UNITY_6000_7_OR_NEWER
    // 窗口和订阅跨 Play Mode 存活，关闭增强时由模块释放。
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class ClassicHierarchyAdapter
    {
        private struct NameMetrics
        {
            internal string Text;
            internal float Width;
            internal float LastAvailableWidth;
            internal float VisibleWidth;
        }

        private static readonly RowCache<RowId, NameMetrics> s_names = new();
        private static readonly GUIContent s_fullName = new();
        private static readonly GUIContent s_nameContent = new();
        private static bool s_subscribed;

        internal static int CachedNameCount => s_names.Count;

        /// <summary>
        /// 传统窗口在不同版本使用不同的对象编号。
        /// </summary>
        /// <param name="enabled">是否订阅行绘制。</param>
        internal static void Configure(bool enabled)
        {
            if (s_subscribed == enabled) return;
            s_subscribed = enabled;
            if (!enabled)
            {
#if UNITY_6000_4_OR_NEWER
                EditorApplication.hierarchyWindowItemByEntityIdOnGUI -= OnHierarchyItemGUI;
#else
                EditorApplication.hierarchyWindowItemOnGUI -= OnHierarchyItemGUI;
#endif
                EditorApplication.hierarchyChanged -= s_names.Clear;
                s_names.Clear();
                s_nameContent.text = null;
                s_fullName.tooltip = null;
                return;
            }

#if UNITY_6000_4_OR_NEWER
            EditorApplication.hierarchyWindowItemByEntityIdOnGUI += OnHierarchyItemGUI;
#else
            EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyItemGUI;
#endif
            EditorApplication.hierarchyChanged += s_names.Clear;
        }

        /// <summary>
        /// 给名称、折叠和预制体导航按钮留出空间。
        /// </summary>
        /// <param name="id">该行的原生对象编号。</param>
        /// <param name="rect">原生行范围。</param>
        internal static void OnHierarchyItemGUI(RowId id, Rect rect)
        {
            var current = Event.current;
            if (current.type != EventType.Repaint && current.type != EventType.MouseDown &&
                current.type != EventType.MouseUp && current.type != EventType.MouseDrag)
            {
                return;
            }

            // 鼠标释放和拖拽仍要让原按钮收到事件，避免打断 IMGUI 的控件编号和热控件。
            var settings = HierarchySettings.instance;
            if (current.type != EventType.Repaint && !settings.HasControls) return;

            var target = FindGameObject(id);
            if (target == null)
            {
                return;
            }

            bool repaint = current.type == EventType.Repaint;
            Rect controls = rect;
            if (settings.HasControls)
            {
                if (!s_names.TryGetValue(id, out var name))
                {
                    s_nameContent.text = target.name;
                    name = new NameMetrics
                    {
                        Text = s_nameContent.text,
                        Width = EditorStyles.label.CalcSize(s_nameContent).x
                    };
                    s_names.Store(id, name);
                }

                // Unity 传入的行已扣除预制体箭头。只在名称实际越界时处理文字末尾。
                float textStart = rect.x + (settings._hideLeadingIcons ? 2f : 18f);
                int requested = HierarchyDrawer.GetRequestedSlotCount(target);
                int slots = HierarchyDrawer.CalculateVisibleSlotCount(requested, rect.xMax - textStart, name.Width);
                controls.xMin = rect.xMax - slots * HierarchyDrawer.SlotWidth;
                if (slots > 0 && repaint && textStart + name.Width + 4f > controls.xMin)
                    TruncateName(id, target, name, controls, textStart);
            }

            if (repaint && settings.HasBackground)
            {
                Rect row = rect;
                row.xMin = 0;
                HierarchyDrawer.DrawBackground(row, rect.y);
                if (settings._treeLines)
                {
                    var layout = TreeGuideLayout.FromClassicRow(rect.x, EditorGUIUtility.pixelsPerPoint);
                    HierarchyDrawer.DrawTree(row, target.transform, layout);
                }
            }

            if (settings.HasControls) HierarchyDrawer.DrawControls(target, controls);
        }

        // 传统窗口在回调前已绘制完文字，只重绘越界部分。隔行底色和分隔线随后统一叠加。
        private static void TruncateName(RowId id, GameObject target, NameMetrics name, Rect controls,
            float textStart)
        {
            const float ellipsisWidth = 16f;
            float available = controls.xMin - textStart - ellipsisWidth;
            if (name.LastAvailableWidth != available)
            {
                // 按实际字形边界截断，防止半个汉字残留。窗口宽度不变时不重复排版。
                var style = GUI.skin.GetStyle("TV Line");
                s_nameContent.text = name.Text;
                var bounds = new Rect(0, 0, name.Width + 16f, controls.height);
                int index = style.GetCursorStringIndex(bounds, s_nameContent, new Vector2(available, 0));
                name.VisibleWidth = style.GetCursorPixelPosition(bounds, s_nameContent, index).x;
                name.LastAvailableWidth = available;
                s_names.Store(id, name);
            }
            Rect tail = controls;
            tail.xMin = textStart + Mathf.Clamp(name.VisibleWidth, 0f, available + 5f);
            if (!PrefabUtility.IsAnyPrefabInstanceRoot(target)) tail.xMax += HierarchyDrawer.SlotWidth;
            bool selected = Selection.Contains(target);
            bool focused = selected && GUIUtility.keyboardControl != 0 && !EditorGUIUtility.editingTextField &&
                EditorWindow.focusedWindow?.GetType() == ClassicTreeAdapter.HierarchyWindowType;
            // 传统树的空白背景，随后沿用当前皮肤的选中样式。
            float shade = EditorGUIUtility.isProSkin ? 56f / 255f : 200f / 255f;
            EditorGUI.DrawRect(tail, new Color(shade, shade, shade));
            if (selected)
                GUI.skin.GetStyle("TV Selection").Draw(tail, false, false, true, focused);

            var center = new Vector2(tail.x + 5.5f, tail.center.y + 4f);
            var textColor = focused ? Color.white : EditorStyles.label.normal.textColor;
            HierarchyDrawer.DrawEllipsis(center, textColor, 1.4f);
            Rect label = controls;
            label.xMin = textStart;
            label.xMax = controls.xMin;
            if (label.Contains(Event.current.mousePosition))
            {
                s_fullName.tooltip = name.Text;
                GUI.Label(label, s_fullName, GUIStyle.none);
            }
        }

        private static GameObject FindGameObject(RowId id)
        {
#if UNITY_6000_3_OR_NEWER
            return EditorUtility.EntityIdToObject(id) as GameObject;
#else
            return EditorUtility.InstanceIDToObject(id) as GameObject;
#endif
        }
    }
}
