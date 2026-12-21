using UnityEditor;
using UnityEngine;

namespace UnityEditorPlus.Editor.Inspector
{
    [FilePath(SettingsPaths.Directory + "InspectorSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class InspectorSettings : SettingsAsset<InspectorSettings>
    {
        [SerializeField] internal bool _enabled = true;
        [SerializeField] internal bool _folderColors = true;
        [SerializeField] internal bool _folderIcons = true;

        [InitializeOnLoadMethod]
        private static void Initialize() => EditorApplication.delayCall += () => instance.Refresh();

        internal override void Refresh() => InspectorEnhancement.Configure(_enabled);

        internal override void ResetValues()
        {
            _enabled = true;
            _folderColors = true;
            _folderIcons = true;
        }
    }
}
