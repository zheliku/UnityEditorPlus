using UnityEditor;
using UnityEngine;

namespace UnityEditorPlus.Editor.Hierarchy
{
    [FilePath(SettingsPaths.Directory + "HierarchySettings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class HierarchySettings : SettingsAsset<HierarchySettings>
    {
        private const int MinIcons = 1;
        private const int MaxIcons = 10;
        private const int DefaultIcons = 5;

        [SerializeField] internal bool _enabled = true;
        [SerializeField] internal bool _treeLines = true;
        [SerializeField] internal bool _alternateRows = true;
        [SerializeField] internal bool _separators = false;
        [SerializeField] internal bool _components = true;
        [SerializeField, Range(MinIcons, MaxIcons)] internal int _maxIcons = DefaultIcons;
        [SerializeField] internal bool _activeToggle = true;
        [SerializeField] internal bool _hideLeadingIcons;
        [SerializeField] internal bool _tintToolkitRows;
        [SerializeField] internal TreeShortcuts _shortcuts = new();

        // 手动编辑或迁移的配置可能绕过 Inspector 的 Range 限制。
        internal int IconLimit => Mathf.Clamp(_maxIcons, MinIcons, MaxIcons);
        internal bool HasBackground => _treeLines || _alternateRows || _separators;
        internal bool HasToolkitBackground => _treeLines || _separators || _tintToolkitRows;
        internal bool HasControls => _components || _activeToggle;

        [InitializeOnLoadMethod]
        private static void Initialize() => EditorApplication.delayCall += () => instance.Refresh();

        internal override void Refresh() => HierarchyEnhancement.Configure(_enabled);

        internal override void ResetValues()
        {
            _enabled = true;
            _treeLines = true;
            _alternateRows = true;
            _separators = false;
            _components = true;
            _maxIcons = DefaultIcons;
            _activeToggle = true;
            _hideLeadingIcons = false;
            _tintToolkitRows = false;
            _shortcuts = new TreeShortcuts();
        }
    }
}
