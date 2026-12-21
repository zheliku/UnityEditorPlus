using System;
using UnityEditor;
using UnityEngine;

namespace UnityEditorPlus.Editor.FolderStyles
{
    /// <summary>
    /// 按文件夹名称匹配，或用 GUID 跟踪一个指定目录。
    /// </summary>
    [Serializable]
    internal sealed class FolderRule
    {
        /// <summary>
        /// 要匹配的文件夹名称。
        /// </summary>
        [SerializeField] internal string _name;

        /// <summary>
        /// 按指定文件夹匹配。
        /// </summary>
        [SerializeField] internal bool _byFolder;

        /// <summary>
        /// 指定文件夹的资源标识。
        /// </summary>
        [SerializeField] internal string _guid;

        /// <summary>
        /// 文件夹底色。
        /// </summary>
        [SerializeField] internal Color _color;

        /// <summary>
        /// 是否把样式用于子文件夹。
        /// </summary>
        [SerializeField] internal bool _recursive;

        /// <summary>
        /// 用户指定的图标。
        /// </summary>
        [SerializeField] internal Texture2D _icon;

        // Icons.meta 在 UPM 和 Assets 安装中使用同一 GUID，移动插件目录后仍能定位。
        private const string DefaultIconFolderGuid = "e81ddabe8bea4f319c107b4f7679311a";
        private static readonly char[] s_invalidFileNameCharacters = { '/', '\\', ':' };
        [NonSerialized] private Texture2D _cachedDefaultIcon;
        [NonSerialized] private string _cachedFolderName;

        /// <summary>
        /// 优先显示用户选择的图案，按名称匹配的内置图案只在首次绘制时加载。
        /// </summary>
        internal Texture2D Icon
        {
            get
            {
                if (_icon != null)
                {
                    return _icon;
                }

                if (_byFolder)
                {
                    return null;
                }

                if (_cachedFolderName != _name)
                {
                    _cachedFolderName = _name;
                    _cachedDefaultIcon = null;
                    if (!string.IsNullOrEmpty(_name) && _name.IndexOfAny(s_invalidFileNameCharacters) < 0)
                    {
                        string folder = AssetDatabase.GUIDToAssetPath(DefaultIconFolderGuid);
                        if (!string.IsNullOrEmpty(folder))
                            _cachedDefaultIcon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{_name}.png");
                    }
                }

                return _cachedDefaultIcon;
            }
        }

        /// <summary>
        /// 创建一条按名称匹配的目录规则。
        /// </summary>
        /// <param name="name">文件夹名称。</param>
        /// <param name="red">红色分量。</param>
        /// <param name="green">绿色分量。</param>
        /// <param name="blue">蓝色分量。</param>
        internal FolderRule(string name, byte red, byte green, byte blue)
        {
            _name = name;
            _color = new Color32(red, green, blue, 255);
        }
    }
}
