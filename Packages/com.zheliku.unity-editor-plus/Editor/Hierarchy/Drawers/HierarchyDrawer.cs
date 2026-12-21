using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UnityEditorPlus.Editor.Hierarchy
{
    /// <summary>
    /// 两种层级窗口共用的树线、组件入口和物体开关。
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    // 窗口和订阅跨 Play Mode 存活，关闭增强时由模块释放。
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class HierarchyDrawer
    {
        internal const float SlotWidth = 17f;
        private static readonly Dictionary<Type, GUIContent> s_componentIcons = new();
        private static readonly GUIContent s_overflowButton = new("", "Show all components");
        private static readonly GUIContent s_missingScript = new("!", "Missing script");
        private static readonly GUIContent s_activeToggle = new("", "Active Self");

        internal static int GetRequestedSlotCount(GameObject target)
        {
            var settings = HierarchySettings.instance;
            int iconCount = settings._components ? Mathf.Min(settings.IconLimit, target.GetComponentCount()) : 0;
            return iconCount + (settings._activeToggle ? 1 : 0);
        }

        /// <summary>短名称显示全称，长名称保留可读前缀，剩余位置留给组件菜单和开关。</summary>
        internal static int CalculateVisibleSlotCount(int requestedSlots, float availableWidth, float nameWidth)
        {
            // 长名称不参与挤压图标。窄列给文字约四成宽度，宽列将组件占位限制在实际需求内。
            float reservedNameWidth = Mathf.Min(nameWidth, Mathf.Clamp(availableWidth * 0.4f, 48f, 72f));
            int availableSlots = Mathf.FloorToInt((availableWidth - reservedNameWidth - 8f) / SlotWidth);
            return Mathf.Clamp(availableSlots, 0, requestedSlots);
        }

        internal static void ClearIconCache() => s_componentIcons.Clear();

        internal static void DrawBackground(Rect row, float y)
        {
            var settings = HierarchySettings.instance;
            EditorRow.DrawBackground(row, y, settings._alternateRows, settings._separators);
        }

        /// <summary>
        /// 父级的最后一个子节点用折线收尾，其他节点保留往下的竖线。
        /// </summary>
        /// <param name="row">可见行范围。</param>
        /// <param name="node">当前物体。</param>
        /// <param name="arrow">折叠按钮中心的横坐标。</param>
        /// <param name="indent">每层缩进。</param>
        internal static void DrawTree(Rect row, Transform node, float arrow, float indent)
        {
            Transform parent = node.parent;
            arrow -= indent;
            if (parent == null || arrow < row.xMin) return;

            bool lastChild = node.GetSiblingIndex() == parent.childCount - 1;
            EditorRow.DrawBranch(row, arrow, indent, lastChild);
            node = parent;
            parent = node.parent;
            if (parent == null) return;

            float stroke = 1f / EditorGUIUtility.pixelsPerPoint;
            Color color = GeneralSettings.instance._lineColor;
            while (parent != null)
            {
                arrow -= indent;
                if (arrow < row.xMin) break;
                if (node.GetSiblingIndex() < parent.childCount - 1)
                {
                    EditorGUI.DrawRect(new Rect(arrow, row.y, stroke, row.height), color);
                }
                node = parent;
                parent = node.parent;
            }
        }

        /// <summary>
        /// 在物体名右边显示组件。空间不足时用最后一格打开完整列表。
        /// </summary>
        /// <param name="target">这一行的物体。</param>
        /// <param name="area">保留给图标的区域。</param>
        internal static void DrawControls(GameObject target, Rect area)
        {
            var settings = HierarchySettings.instance;
            int availableSlots = Mathf.FloorToInt(area.width / SlotWidth);
            if (availableSlots <= 0)
            {
                return;
            }

            var rect = new Rect(area.xMax - SlotWidth, area.center.y - 8f, 16f, 16f);
            if (settings._activeToggle && (!settings._components || availableSlots > 1))
            {
                using (new EditorGUI.DisabledScope((target.hideFlags & HideFlags.NotEditable) != 0))
                {
                    bool wasActive = target.activeSelf;
                    bool active = GUI.Toggle(rect, wasActive, s_activeToggle);
                    if (active != wasActive)
                    {
                        SetActiveWithUndo(target, active);
                        return;
                    }
                }

                availableSlots--;
                rect.x -= SlotWidth;
            }

            if (!settings._components)
            {
                return;
            }

            int total = target.GetComponentCount();
            int visibleCount = Mathf.Min(Mathf.Min(settings.IconLimit, availableSlots), total);
            bool overflow = visibleCount < total;
            rect.x -= (visibleCount - 1) * SlotWidth;
            for (int i = 0; i < visibleCount; i++)
            {
                if (overflow && i == visibleCount - 1)
                {
                    if (DrawOverflowButton(rect)) ShowComponentMenu(target, rect);
                    return;
                }

                Component component = target.GetComponentAtIndex(i);
                if (GUI.Button(rect, GetComponentIcon(component), GUIStyle.none) && component != null)
                {
                    EditorUtility.OpenPropertyEditor(component);
                    return;
                }

                rect.x += SlotWidth;
            }
        }

        private static bool DrawOverflowButton(Rect rect)
        {
            bool clicked = GUI.Button(rect, s_overflowButton, GUIStyle.none);
            if (Event.current.type == EventType.Repaint)
                DrawEllipsis(rect.center, EditorStyles.label.normal.textColor, 2f);
            return clicked;
        }

        // 文本省略号在 Unity 6 触发额外排版分配，名称末尾和菜单图案都直接画点。
        internal static void DrawEllipsis(Vector2 center, Color color, float size)
        {
            var dot = new Rect(center.x - 3.5f - size * 0.5f, center.y - size * 0.5f, size, size);
            for (int i = 0; i < 3; i++)
            {
                EditorGUI.DrawRect(dot, color);
                dot.x += 3.5f;
            }
        }

        /// <summary>
        /// 记录场景和预制体实例的启用状态变化。
        /// </summary>
        /// <param name="target">要修改的物体。</param>
        /// <param name="active">自身启用状态。</param>
        internal static void SetActiveWithUndo(GameObject target, bool active)
        {
            Undo.RecordObject(target, "Set GameObject Active");
            target.SetActive(active);
            if (PrefabUtility.IsPartOfPrefabInstance(target))
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            }
        }

        /// <summary>
        /// 按组件类型复用图标和完整类型名，不缓存场景实例。
        /// </summary>
        /// <param name="component">当前组件，脚本丢失时为空。</param>
        /// <returns>图标和提示文字。</returns>
        private static GUIContent GetComponentIcon(Component component)
        {
            if (component == null)
            {
                return s_missingScript;
            }

            Type type = component.GetType();
            if (!s_componentIcons.TryGetValue(type, out GUIContent icon))
            {
                icon = new GUIContent(AssetPreview.GetMiniThumbnail(component), type.FullName ?? type.Name);
                s_componentIcons.Add(type, icon);
            }

            return icon;
        }

        /// <summary>
        /// 在菜单中保留组件顺序和重复挂载的实例。
        /// </summary>
        /// <param name="target">当前物体。</param>
        /// <param name="anchor">菜单按钮位置。</param>
        private static void ShowComponentMenu(GameObject target, Rect anchor)
        {
            var menu = new GenericMenu();
            int total = target.GetComponentCount();
            for (int i = 0; i < total; i++)
            {
                Component component = target.GetComponentAtIndex(i);
                GUIContent icon = GetComponentIcon(component);
                var label = new GUIContent($"{i + 1}. {icon.tooltip}", icon.image);
                if (component == null)
                {
                    menu.AddDisabledItem(label);
                }
                else
                {
                    menu.AddItem(
                        label,
                        false,
                        () =>
                        {
                            if (component != null)
                            {
                                EditorUtility.OpenPropertyEditor(component);
                            }
                        }
                    );
                }
            }

            menu.DropDown(anchor);
        }
    }
}
