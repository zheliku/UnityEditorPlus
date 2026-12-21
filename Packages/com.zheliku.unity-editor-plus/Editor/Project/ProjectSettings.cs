using UnityEditor;
using UnityEngine;

namespace UnityEditorPlus.Editor.Project
{
    [FilePath(SettingsPaths.Directory + "ProjectSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class ProjectSettings : SettingsAsset<ProjectSettings>
    {
        [SerializeField] internal bool _enabled = true;
        [SerializeField] internal bool _treeLines = true;
        [SerializeField] internal bool _alternateRows = true;
        [SerializeField] internal bool _separators = false;
        [SerializeField] internal bool _folderColors = true;
        [SerializeField] internal bool _folderIcons = true;

        [SerializeField] internal TreeShortcuts _shortcuts = new();

        [InitializeOnLoadMethod]
        private static void Initialize() => EditorApplication.delayCall += () => instance.Refresh();

        internal override void Refresh() => ProjectEnhancement.Configure(_enabled);

        internal override void ResetValues()
        {
            _enabled = true;
            _treeLines = true;
            _alternateRows = true;
            _separators = false;
            _folderColors = true;
            _folderIcons = true;
            _shortcuts = new TreeShortcuts();
        }
    }
}
