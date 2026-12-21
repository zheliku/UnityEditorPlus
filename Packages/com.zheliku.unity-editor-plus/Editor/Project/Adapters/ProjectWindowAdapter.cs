using System;
using System.Linq.Expressions;
using System.Reflection;
using UnityEditor;
#if UNITY_6000_3_OR_NEWER
using FolderId = UnityEngine.EntityId;
using TreeState = UnityEditor.IMGUI.Controls.TreeViewState<UnityEngine.EntityId>;
#else
using FolderId = System.Int32;
using TreeState = UnityEditor.IMGUI.Controls.TreeViewState;
#endif

namespace UnityEditorPlus.Editor.Project
{
    /// <summary>
    /// 读取当前 Project 窗口自己的展开状态，不修改 Unity 的树或图标缓存。
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class ProjectWindowAdapter
    {
        /// <summary>
        /// Unity 的行回调没有提供所属窗口。只在初始化时解析窗口和树字段。
        /// </summary>
        private static readonly Func<TreeState> s_getCurrentTreeState = TryCreateTreeStateReader();

        internal static bool IsExpanded(FolderId id) => s_getCurrentTreeState()?.expandedIDs?.BinarySearch(id) >= 0;

        private static Func<TreeState> TryCreateTreeStateReader()
        {
            try
            {
                return CreateTreeStateReader();
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException
                or AmbiguousMatchException or MemberAccessException or NotSupportedException or TypeLoadException)
            {
                // Unity 修改内部字段类型时仅失去展开形状。
                return static () => null;
            }
        }

        /// <summary>
        /// 兼容单列资产树与双列文件夹树，其他宿主没有目录展开状态。
        /// </summary>
        /// <returns>当前窗口的树状态读取器。</returns>
        private static Func<TreeState> CreateTreeStateReader()
        {
            const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Assembly editor = typeof(EditorWindow).Assembly;
            Type host = editor.GetType("UnityEditor.HostView");
            Type browser = editor.GetType("UnityEditor.ProjectBrowser");
            var current = editor.GetType("UnityEditor.GUIView")?.GetProperty(
                "current",
                BindingFlags.Static | BindingFlags.Public
            );
            var view = host?.GetProperty("actualView", Instance);
            var assetTree = browser?.GetField("m_AssetTreeState", Instance);
            var folderTree = browser?.GetField("m_FolderTreeState", Instance);
            var isTwoColumns = browser?.GetMethod("IsTwoColumns", Instance);
            if (current?.GetMethod == null || view?.GetMethod == null || isTwoColumns?.ReturnType != typeof(bool)
                || isTwoColumns.GetParameters().Length != 0 || assetTree == null || folderTree == null)
            {
                return static () => null;
            }

            var window = Expression.Variable(browser);
            var hostView = Expression.Variable(host);
            var nullTreeState = Expression.Constant(null, typeof(TreeState));
            // Unity 的字段可能声明为 TreeViewState 的派生类型，不能直接比较类型是否相等。
            var tree = Expression.Condition(
                Expression.Call(window, isTwoColumns),
                Expression.TypeAs(Expression.Field(window, folderTree), typeof(TreeState)),
                Expression.TypeAs(Expression.Field(window, assetTree), typeof(TreeState))
            );
            var readTreeState = Expression.Block(
                new[] { hostView, window },
                Expression.Assign(hostView, Expression.TypeAs(Expression.Property(null, current), host)),
                Expression.Assign(
                    window,
                    Expression.Condition(
                        Expression.ReferenceEqual(hostView, Expression.Constant(null)),
                        Expression.Constant(null, browser),
                        Expression.TypeAs(Expression.Property(hostView, view), browser)
                    )
                ),
                Expression.Condition(
                    Expression.ReferenceEqual(window, Expression.Constant(null)),
                    nullTreeState,
                    tree
                )
            );
            return Expression.Lambda<Func<TreeState>>(readTreeState).Compile();
        }
    }
}
