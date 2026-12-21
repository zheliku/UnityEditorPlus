#if UNITY_6000_3_OR_NEWER
using FolderId = UnityEngine.EntityId;
using FolderIterator = UnityEditor.HierarchyIterator;
#else
using FolderId = System.Int32;
using FolderIterator = UnityEditor.HierarchyProperty;
#endif

namespace UnityEditorPlus.Editor
{
    /// <summary>目录迭代 API 在 6.3 切换为 EntityId，调用方只读取原生标识和空目录状态。</summary>
    internal readonly struct FolderInfo
    {
        internal readonly FolderId Id;
        internal readonly bool Empty;

        internal FolderInfo(string path)
        {
            var folder = new FolderIterator(path);
#if UNITY_6000_3_OR_NEWER
            Id = folder.entityId;
#else
            Id = folder.instanceID;
#endif
            Empty = !folder.hasChildren;
        }
    }
}
