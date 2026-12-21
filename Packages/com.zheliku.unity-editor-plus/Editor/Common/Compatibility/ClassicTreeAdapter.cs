using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
#if UNITY_6000_3_OR_NEWER
using ItemId = UnityEngine.EntityId;
using TreeItem = UnityEditor.IMGUI.Controls.TreeViewItem<UnityEngine.EntityId>;
using TreeState = UnityEditor.IMGUI.Controls.TreeViewState<UnityEngine.EntityId>;
#else
using ItemId = System.Int32;
using TreeItem = UnityEditor.IMGUI.Controls.TreeViewItem;
using TreeState = UnityEditor.IMGUI.Controls.TreeViewState;
#endif

namespace UnityEditorPlus.Editor
{
    /// <summary>传统 Hierarchy 与 Project 共用 IMGUI 树。仅在快捷键命中时访问当前窗口的控制器。</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class ClassicTreeAdapter
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Type s_hierarchy =
            typeof(EditorWindow).Assembly.GetType("UnityEditor.SceneHierarchyWindow");
        private static readonly Type s_browser = typeof(EditorWindow).Assembly.GetType("UnityEditor.ProjectBrowser");

        internal static Type HierarchyWindowType => s_hierarchy;
        internal static Type ProjectWindowType => s_browser;

        internal static object GetHierarchyTree(EditorWindow window) =>
            ReadProperty(ReadProperty(window, "sceneHierarchy"), "treeView");

        internal static bool ExecuteHierarchy(EditorWindow window, Vector2? pointer, TreeCommand command)
        {
            if (window.GetType() != s_hierarchy || IsSearching(window)) return false;
            return Execute(window, GetHierarchyTree(window), pointer, command, foldersOnly: false);
        }

        internal static bool ExecuteProject(EditorWindow window, Vector2? pointer, TreeCommand command)
        {
            if (window.GetType() != s_browser || IsSearching(window)) return false;
            var filter = s_browser.GetField("m_SearchFilter", Instance)?.GetValue(window);
            if (GetMethod(filter, "IsSearching")?.Invoke(filter, null) is true) return false;
            if (GetMethod(window, "IsTwoColumns")?.Invoke(window, null) is not bool twoColumns) return false;
            var tree = s_browser.GetField(twoColumns ? "m_FolderTree" : "m_AssetTree", Instance)?.GetValue(window);
            return Execute(window, tree, pointer, command, true);
        }

        private static bool Execute(EditorWindow window, object tree, Vector2? pointer, TreeCommand command,
            bool foldersOnly)
        {
            var data = ReadProperty(tree, "data");
            if (data == null || ReadProperty(tree, "state") is not TreeState state) return false;
            if (GetMethod(data, "GetRows")?.Invoke(data, null) is not IList<TreeItem> rows) return false;
            // 指针落到叶子或文件上时仍允许选中的父节点响应。
            var item = pointer.HasValue ? FindHovered(tree, state, rows, pointer.Value) : null;
            if (!CanToggle(item, foldersOnly))
            {
                if (state.selectedIDs.Count == 0) return false;
                var selected = state.selectedIDs.Contains(state.lastClickedID)
                    ? state.lastClickedID : state.selectedIDs[0];
                item = GetMethod(tree, "FindItem", typeof(ItemId))?.Invoke(tree, new object[] { selected }) as TreeItem;
                if (!CanToggle(item, foldersOnly)) return false;
            }

            string method = command == TreeCommand.ToggleBranch ? "SetExpandedWithChildren" : "SetExpanded";
            var apply = GetMethod(data, method, typeof(ItemId), typeof(bool));
            if (apply == null) return false;
            bool expand = state.expandedIDs.BinarySearch(item.id) < 0;
            apply.Invoke(data, new object[] { item.id, expand });
            window.Repaint();
            return true;
        }

        private static bool CanToggle(TreeItem item, bool foldersOnly)
        {
            if (item == null || !item.hasChildren) return false;
            if (!foldersOnly) return true;
            string path = AssetDatabase.GetAssetPath(item.id);
            return AssetDatabase.IsValidFolder(path) || item.depth == 0 && item.displayName == "Packages";
        }

        private static TreeItem FindHovered(object tree, TreeState state, IList<TreeItem> rows, Vector2 pointer)
        {
            if (GetMethod(tree, "GetTotalRect")?.Invoke(tree, null) is not Rect bounds || !bounds.Contains(pointer))
                return null;
            var gui = ReadProperty(tree, "gui");
            var getRow = GetMethod(gui, "GetRowRect", typeof(int), typeof(float));
            if (getRow == null) return null;

            // 用原生行矩形二分查找，兼容滚动、不同的行高和场景标题。
            float y = pointer.y - bounds.y + state.scrollPos.y;
            int low = 0;
            int high = rows.Count - 1;
            var arguments = new object[] { 0, bounds.width };
            while (low <= high)
            {
                int index = low + (high - low) / 2;
                arguments[0] = index;
                if (getRow.Invoke(gui, arguments) is not Rect row) break;
                if (y < row.yMin) high = index - 1;
                else if (y >= row.yMax) low = index + 1;
                else return rows[index];
            }
            return null;
        }

        private static bool IsSearching(EditorWindow window) =>
            ReadProperty(window, "hasSearchFilter") is true || ReadProperty(window, "hasSearchFilterFocus") is true;

        private static object ReadProperty(object target, string name) =>
            target?.GetType().GetProperty(name, Instance)?.GetValue(target);

        private static MethodInfo GetMethod(object target, string name, params Type[] parameters) =>
            target?.GetType().GetMethod(name, Instance, null, parameters, null);
    }
}
