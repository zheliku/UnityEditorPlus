using UnityEditor;
using UnityEngine;
using UnityEditorPlus.Editor.FolderStyles;

namespace UnityEditorPlus.Editor.Inspector
{
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class InspectorEnhancement
    {
        // 避免每次重绘都让 Unity 把同一个目录转换成 GUID。保留最后一个目标即可。
        private static DefaultAsset s_lastFolder;
        private static string s_lastFolderGuid;

        internal static void Configure(bool enabled)
        {
            UnityEditor.Editor.finishedDefaultHeaderGUI -= DrawFolderHeader;
            var settings = InspectorSettings.instance;
            if (enabled && (settings._folderColors || settings._folderIcons))
            {
                FolderStyleResolver.Subscribe(RepaintFolderInspectors);
                UnityEditor.Editor.finishedDefaultHeaderGUI += DrawFolderHeader;
            }
            else
            {
                FolderStyleResolver.Unsubscribe(RepaintFolderInspectors);
            }
            RepaintFolderInspectors();
        }

        private static void RepaintFolderInspectors()
        {
            s_lastFolder = null;
            s_lastFolderGuid = null;
            foreach (var editor in Resources.FindObjectsOfTypeAll<UnityEditor.Editor>())
            {
                if (editor.target is DefaultAsset)
                {
                    editor.Repaint();
                }
            }
        }

        /// <summary>
        /// 按 Inspector 实际查看的目录绘制，锁定的窗口不跟随其他选择。
        /// </summary>
        /// <param name="editor">正在绘制标题的编辑器。</param>
        internal static void DrawFolderHeader(UnityEditor.Editor editor)
        {
            if (Event.current.type != EventType.Repaint || editor.target is not DefaultAsset folder ||
                editor.targets.Length != 1)
            {
                return;
            }

            if (s_lastFolder != folder)
            {
                if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(folder, out string guid, out long _)) return;
                s_lastFolder = folder;
                s_lastFolderGuid = guid;
            }

            var entry = FolderStyleResolver.GetEntry(s_lastFolderGuid);
            if (entry.Rule == null) return;

            var settings = InspectorSettings.instance;
            FolderIcon.Draw(new Rect(6, 6, 32, 32), entry.Rule, false, entry.Folder.Empty,
                settings._folderColors, settings._folderIcons);
        }
    }
}
