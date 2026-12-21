using UnityEditor;

namespace UnityEditorPlus.Editor.Hierarchy
{
    internal static class HierarchyEnhancement
    {
#if UNITY_6000_5_OR_NEWER
        internal static bool SupportsToolkitHierarchy => true;
#else
        internal static bool SupportsToolkitHierarchy => false;
#endif

        /// <summary>
        /// 切换当前编辑器支持的层级窗口。
        /// </summary>
        /// <param name="enabled">是否启用增强。</param>
        internal static void Configure(bool enabled)
        {
            var settings = HierarchySettings.instance;
            System.Func<TreeShortcuts> shortcuts = enabled ? static () => HierarchySettings.instance._shortcuts : null;
            TreeShortcutRouter.Configure(ClassicTreeAdapter.HierarchyWindowType, shortcuts,
                ClassicTreeAdapter.ExecuteHierarchy);
            bool drawRows = enabled && (settings.HasBackground || settings.HasControls);
            ClassicHierarchyAdapter.Configure(drawRows);
            ClassicHierarchyIcons.Configure(enabled && settings._hideLeadingIcons);
#if UNITY_6000_5_OR_NEWER
            TreeShortcutRouter.Configure(typeof(Unity.Hierarchy.Editor.HierarchyWindow), shortcuts,
                ToolkitHierarchyAdapter.Execute);
            bool enhanceRows = settings.HasControls || settings.HasToolkitBackground || settings._hideLeadingIcons;
            ToolkitHierarchyAdapter.Configure(enabled && enhanceRows);
#endif
            if (!enabled || !settings._components)
            {
                HierarchyDrawer.ClearIconCache();
            }
            EditorApplication.RepaintHierarchyWindow();
        }
    }
}
