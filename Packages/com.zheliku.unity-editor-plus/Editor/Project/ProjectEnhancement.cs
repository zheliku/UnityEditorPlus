using UnityEditor;
using UnityEngine;
using UnityEditorPlus.Editor.FolderStyles;

namespace UnityEditorPlus.Editor.Project
{
    internal static class ProjectEnhancement
    {
        internal static void Configure(bool enabled)
        {
            EditorApplication.projectWindowItemOnGUI -= DrawProjectItem;
            var settings = ProjectSettings.instance;
            TreeShortcutRouter.Configure(ClassicTreeAdapter.ProjectWindowType,
                enabled ? static () => ProjectSettings.instance._shortcuts : null, ClassicTreeAdapter.ExecuteProject);
            bool needsPaths = settings._treeLines || settings._folderColors || settings._folderIcons;
            if (enabled && (needsPaths || settings._alternateRows || settings._separators))
            {
                EditorApplication.projectWindowItemOnGUI += DrawProjectItem;
            }

            if (enabled && needsPaths)
            {
                FolderStyleResolver.Subscribe(EditorApplication.RepaintProjectWindow);
            }
            else
            {
                FolderStyleResolver.Unsubscribe(EditorApplication.RepaintProjectWindow);
            }
            EditorApplication.RepaintProjectWindow();
        }

        /// <summary>
        /// 只在首次显示时查询资源路径。网格只画图标，不给缩略图画树线。
        /// </summary>
        /// <param name="guid">Unity 传入的资源 GUID。</param>
        /// <param name="rect">项目窗口中的显示区域。</param>
        internal static void DrawProjectItem(string guid, Rect rect)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(guid) || rect.height <= 0)
            {
                return;
            }

            var settings = ProjectSettings.instance;
            bool isGrid = rect.height > 24f;
            bool drawFolderStyle = settings._folderColors || settings._folderIcons;
            bool drawTreeLines = !isGrid && settings._treeLines && rect.x >= TreeGuideLayout.ClassicIndent * 2f;
            if (!isGrid)
            {
                EditorRow.DrawBackground(rect, rect.y, settings._alternateRows, settings._separators);
            }
            if (!drawFolderStyle && !drawTreeLines) return;

            var entry = FolderStyleResolver.GetEntry(guid, drawFolderStyle);
            if (drawTreeLines && entry.Depth > 0)
            {
                DrawTreeLines(rect, entry.Depth);
            }

            if (!drawFolderStyle || entry.Rule == null)
            {
                return;
            }

            float size = isGrid ? Mathf.Min(rect.width, rect.height - 14f) : 16f;
            float iconLeft = isGrid ? rect.center.x - size * 0.5f : rect.x;
            var iconRect = new Rect(iconLeft, rect.y, size, size);
            bool canExpand = settings._folderColors && !isGrid && !entry.Folder.Empty &&
                rect.x >= TreeGuideLayout.ClassicIndent * 2f;
            bool isExpanded = canExpand && ProjectWindowAdapter.IsExpanded(entry.Folder.Id);
            FolderIcon.Draw(iconRect, entry.Rule, isExpanded, entry.Folder.Empty,
                settings._folderColors, settings._folderIcons);
        }

        private static void DrawTreeLines(Rect row, int depth)
        {
            float scale = EditorGUIUtility.pixelsPerPoint;
            var layout = TreeGuideLayout.FromClassicRow(row.x, scale);
            EditorRow.DrawBranch(row, layout.GetAncestorX(1), layout.Indent, false);
            if (depth < 2) return;

            float stroke = 1f / scale;
            Color color = GeneralSettings.instance._lineColor;
            for (int distance = 2; distance <= depth; distance++)
            {
                float x = layout.GetAncestorX(distance);
                if (x < 0) break;
                EditorGUI.DrawRect(new Rect(x, row.y, stroke, row.height), color);
            }
        }
    }
}
