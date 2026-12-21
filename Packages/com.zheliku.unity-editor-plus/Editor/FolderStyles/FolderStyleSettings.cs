using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UnityEditorPlus.Editor.FolderStyles
{
    [FilePath(SettingsPaths.Directory + "FolderStyleSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class FolderStyleSettings : SettingsAsset<FolderStyleSettings>
    {
        /// <summary>
        /// 目录匹配规则，条件相同时按列表顺序取第一条。
        /// </summary>
        [SerializeField] internal List<FolderRule> _folders = CreateDefaults();

        /// <summary>
        /// 创建可单独修改的内置目录规则。
        /// </summary>
        /// <returns>常用目录及对应颜色。</returns>
        internal static List<FolderRule> CreateDefaults()
        {
            return new List<FolderRule>
            {
                new("Scripts", 78, 176, 149),
                new("Editor", 146, 125, 212),
                new("Scenes", 235, 163, 68),
                new("Prefabs", 78, 159, 223),
                new("Resources", 220, 112, 121),
                new("Audio", 209, 123, 182),
                new("Textures", 127, 181, 90),
                new("Animations", 75, 170, 189),
                new("Data", 189, 145, 90),
                new("Extensions", 98, 157, 221),
                new("Fonts", 138, 127, 215),
                new("Icons", 69, 180, 151),
                new("Materials", 236, 150, 88),
                new("Meshes", 59, 170, 164),
                new("Plugins", 189, 139, 219),
                new("Project", 226, 163, 78),
                new("Shaders", 106, 148, 217),
                new("Terrains", 128, 173, 90),
                new("Physics", 79, 172, 206),
                new("Flares", 217, 152, 59),
                new("Android", 117, 175, 98),
                new("iOS", 109, 157, 219),
                new("Windows", 83, 157, 222),
                new("Mac", 151, 135, 199),
                new("WebGL", 67, 173, 197),
                new("Settings", 154, 131, 212),
                new("UI", 209, 123, 182),
                new("Editor Default Resources", 120, 151, 200),
                new("ModernGameFramework", 60, 191, 166),
                new("AddressableAssetsData", 226, 159, 67)
            };
        }

        internal override void Refresh() => FolderStyleResolver.Invalidate();

        internal override void ResetValues() => _folders = CreateDefaults();
    }
}
