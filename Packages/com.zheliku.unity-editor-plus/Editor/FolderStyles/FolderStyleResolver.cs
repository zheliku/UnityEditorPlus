using System;
using UnityEditor;

namespace UnityEditorPlus.Editor.FolderStyles
{
    /// <summary>
    /// 为 Project 和 Inspector 共用目录规则与路径缓存。
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    // 窗口和订阅跨 Play Mode 存活，关闭增强时由模块释放。
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class FolderStyleResolver
    {
        private static readonly RowCache<string, FolderEntry> s_entries = new();

        // 同名的首条规则可能不继承，子目录仍可命中后面允许继承的规则。
        private static readonly FolderRuleIndex s_directRules = new();
        private static readonly FolderRuleIndex s_inheritedRules = new();
        private static bool s_rulesIndexed;

        /// <summary>
        /// 按 GUID 缓存目录信息，是否展开由各个窗口独立决定。
        /// </summary>
        internal struct FolderEntry
        {
            /// <summary>
            /// 相对于资源根目录的深度。
            /// </summary>
            internal int Depth;

            internal bool StyleResolved;
            internal FolderInfo Folder;

            /// <summary>
            /// 当前生效的目录规则。
            /// </summary>
            internal FolderRule Rule;
        }

        private static event Action Changed;

        internal static int SubscriberCount => Changed?.GetInvocationList().Length ?? 0;
        internal static int CachedEntryCount => s_entries.Count;

        internal static bool TryGetCachedEntry(string guid, out FolderEntry entry) =>
            s_entries.TryGetValue(guid, out entry);

        internal static void Subscribe(Action repaint)
        {
            if (Changed == null)
            {
                EditorApplication.projectChanged += InvalidatePaths;
            }
            Changed -= repaint;
            Changed += repaint;
        }

        internal static void Unsubscribe(Action repaint)
        {
            Changed -= repaint;
            if (Changed == null)
            {
                EditorApplication.projectChanged -= InvalidatePaths;
                Invalidate();
            }
        }

        internal static void Invalidate()
        {
            s_directRules.Clear();
            s_inheritedRules.Clear();
            s_rulesIndexed = false;
            InvalidatePaths();
        }

        // 移动资源只改变路径和目录内容，按 GUID / 名称建立的规则索引仍有效。
        private static void InvalidatePaths()
        {
            s_entries.Clear();
            Changed?.Invoke();
        }

        private static void EnsureRuleIndexes()
        {
            if (s_rulesIndexed) return;

            var rules = FolderStyleSettings.instance._folders;
            s_directRules.Build(rules, inheritedOnly: false);
            s_inheritedRules.Build(rules, inheritedOnly: true);
            s_rulesIndexed = true;
        }

        /// <summary>
        /// 同一层先找指定目录，再匹配名称。只有允许继承的上级规则才参与匹配。
        /// </summary>
        /// <param name="path">文件夹的项目路径。</param>
        /// <param name="guid">该文件夹的 GUID。</param>
        /// <returns>最近的匹配规则，未设置时返回 null。</returns>
        internal static FolderRule Match(string path, string guid)
        {
            EnsureRuleIndexes();
            FolderRuleIndex index = s_directRules;
            int pathLength = path.Length;
            while (pathLength > 0)
            {
                int separatorIndex = path.LastIndexOf('/', pathLength - 1);
                var match = index.FindRule(path, guid, separatorIndex, pathLength);
                if (match != null || separatorIndex < 0 || s_inheritedRules.IsEmpty) return match;

                pathLength = separatorIndex;
                guid = null;
                index = s_inheritedRules;
            }

            return null;
        }

        /// <summary>
        /// Inspector 和项目窗口共用按资源标识缓存的目录信息。
        /// </summary>
        /// <param name="guid">资源标识。</param>
        /// <param name="resolveStyle">只画树线时跳过目录判断和样式索引，Inspector 可按需补全。</param>
        internal static FolderEntry GetEntry(string guid, bool resolveStyle = true)
        {
            bool cached = s_entries.TryGetValue(guid, out var entry);
            if (cached && (!resolveStyle || entry.StyleResolved)) return entry;

            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!cached)
            {
                foreach (char character in path)
                {
                    if (character == '/') entry.Depth++;
                }
            }

            if (resolveStyle)
            {
                entry.StyleResolved = true;
                if (AssetDatabase.IsValidFolder(path))
                {
                    entry.Rule = Match(path, guid);
                    if (entry.Rule != null) entry.Folder = new FolderInfo(path);
                }
            }

            s_entries.Store(guid, entry);
            return entry;
        }
    }
}
