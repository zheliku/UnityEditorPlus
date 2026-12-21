using System;
using System.Collections;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEngine;
#if UNITY_6000_3_OR_NEWER
using TreeItem = UnityEditor.IMGUI.Controls.TreeViewItem<UnityEngine.EntityId>;
#else
using TreeItem = UnityEditor.IMGUI.Controls.TreeViewItem;
#endif

namespace UnityEditorPlus.Editor.Hierarchy
{
    /// <summary>传统窗口的场景行和物体共用图标宽度，但只有场景行走标准树的图标和标签回调。</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class ClassicHierarchyIcons
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly ConditionalWeakTable<EditorWindow, SceneIcons> s_icons = new();
        private static IList s_windows;

        internal static void Configure(bool hide)
        {
            if (hide == (s_windows != null)) return;
            if (!hide)
            {
                Restore();
                return;
            }

            var getWindows = ClassicTreeAdapter.HierarchyWindowType?.GetMethod("GetAllSceneHierarchyWindows",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            s_windows = getWindows?.Invoke(null, null) as IList;
            if (s_windows == null) return;
            EditorApplication.update += ApplyToNewWindows;
            AssemblyReloadEvents.beforeAssemblyReload += Restore;
            ApplyToNewWindows();
        }

        private static void ApplyToNewWindows()
        {
            if (s_windows == null) return;
            for (int i = 0; i < s_windows.Count; i++)
            {
                if (s_windows[i] is not EditorWindow window || window == null || s_icons.TryGetValue(window, out _))
                    continue;

                var tree = ClassicTreeAdapter.GetHierarchyTree(window);
                var gui = tree?.GetType().GetProperty("gui", Instance)?.GetValue(tree);
                if (gui == null) continue;
                var type = gui.GetType();
                var width = type.GetField("k_IconWidth", Instance);
                var icon = type.GetProperty("iconOverlayGUI", Instance);
                var label = type.GetProperty("labelOverlayGUI", Instance);
                var callback = typeof(Action<TreeItem, Rect>);
                if (width?.FieldType != typeof(float) || width.IsInitOnly ||
                    icon?.PropertyType != callback || label?.PropertyType != callback ||
                    !icon.CanWrite || !label.CanWrite)
                {
                    // API 变更时保留所有原生图标，不能连带隐藏场景标题。
                    Restore();
                    return;
                }
                s_icons.Add(window, new SceneIcons(gui, width, icon, label));
                window.Repaint();
            }
        }

        private static void Restore()
        {
            EditorApplication.update -= ApplyToNewWindows;
            AssemblyReloadEvents.beforeAssemblyReload -= Restore;
            foreach (EditorWindow window in s_windows)
            {
                if (window == null || !s_icons.TryGetValue(window, out var icons)) continue;
                icons.Restore();
                s_icons.Remove(window);
                window.Repaint();
            }
            s_windows = null;
        }

        private sealed class SceneIcons
        {
            private readonly object _gui;
            private readonly PropertyInfo _icon;
            private readonly PropertyInfo _label;
            private readonly float _width;
            private readonly Action<float> _setWidth;

            internal SceneIcons(object gui, FieldInfo width, PropertyInfo icon, PropertyInfo label)
            {
                _gui = gui;
                _icon = icon;
                _label = label;
                _width = (float)width.GetValue(gui);
                // 每个窗口只构建一次，绘制时不通过反射装箱 float。
                var value = Expression.Parameter(typeof(float));
                var field = Expression.Field(Expression.Constant(gui), width);
                _setWidth = Expression.Lambda<Action<float>>(Expression.Assign(field, value), value).Compile();
                _icon.SetValue(gui, (Action<TreeItem, Rect>)_icon.GetValue(gui) + DrawSceneIcon);
                _label.SetValue(gui, (Action<TreeItem, Rect>)_label.GetValue(gui) + EndSceneLabel);
                _setWidth(0);
            }

            private void DrawSceneIcon(TreeItem item, Rect rect)
            {
                // 使用当前行提供的原生图案，给 Unity 紧接着绘制的场景名称留出原始宽度。
                _setWidth(_width);
                if (item.icon == null || Event.current.type != EventType.Repaint) return;
                rect.width = _width;
                GUI.DrawTexture(rect, item.icon, ScaleMode.ScaleToFit);
            }

            private void EndSceneLabel(TreeItem item, Rect rect) => _setWidth(0);

            internal void Restore()
            {
                _icon.SetValue(_gui, (Action<TreeItem, Rect>)_icon.GetValue(_gui) - DrawSceneIcon);
                _label.SetValue(_gui, (Action<TreeItem, Rect>)_label.GetValue(_gui) - EndSceneLabel);
                _setWidth(_width);
            }
        }
    }
}
