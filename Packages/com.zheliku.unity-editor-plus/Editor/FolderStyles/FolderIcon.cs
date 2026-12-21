using UnityEditor;
using UnityEngine;

namespace UnityEditorPlus.Editor.FolderStyles
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class FolderIcon
    {
        private static Texture s_closedFolder;
        private static Texture s_openFolder;
        private static Texture s_emptyFolder;

        /// <summary>
        /// 按原生文件夹形状着色，右下角单独绘制用途图案。
        /// </summary>
        /// <param name="rect">文件夹图标范围。</param>
        /// <param name="rule">匹配的目录规则。</param>
        /// <param name="expanded">当前窗口中是否展开。</param>
        /// <param name="empty">是否为空目录。</param>
        /// <param name="colors">是否为文件夹本体着色。</param>
        /// <param name="icons">是否在右下角显示角标。</param>
        internal static void Draw(Rect rect, FolderRule rule, bool expanded = false, bool empty = false,
            bool colors = true, bool icons = true)
        {
            if (colors)
            {
                DrawFolderTint(rect, rule, expanded, empty);
            }

            Texture badge = icons ? rule.Icon : null;
            if (badge != null)
            {
                float size = Mathf.Clamp(Mathf.Round(rect.width * 0.35f), 9f, 28f);
                float inset = rect.width * 0.06f;
                var badgeRect = new Rect(rect.xMax - inset - size, rect.yMax - inset - size, size, size);
                GUI.DrawTexture(badgeRect, badge, ScaleMode.ScaleToFit);
            }
        }

        private static void DrawFolderTint(Rect rect, FolderRule rule, bool expanded, bool empty)
        {
            Texture image = empty ? GetCachedFolderTexture(ref s_emptyFolder, "d_FolderEmpty Icon")
                : expanded ? GetCachedFolderTexture(ref s_openFolder, "d_FolderOpened Icon")
                : GetCachedFolderTexture(ref s_closedFolder, "d_Folder Icon");
            GUI.DrawTexture(rect, image, ScaleMode.ScaleToFit, true, 0, rule._color, 0, 0);
        }

        private static Texture GetCachedFolderTexture(ref Texture cachedTexture, string iconName)
        {
            if (cachedTexture == null)
            {
                cachedTexture = EditorGUIUtility.IconContent(iconName).image;
            }
            return cachedTexture;
        }
    }
}
