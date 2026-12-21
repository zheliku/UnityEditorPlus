using UnityEditor;
using UnityEngine;

namespace UnityEditorPlus.Editor
{
    [FilePath(SettingsPaths.Directory + "GeneralSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class GeneralSettings : SettingsAsset<GeneralSettings>
    {
        [SerializeField] internal Color _lineColor = DefaultLine;
        [SerializeField] internal Color _rowColor = DefaultRow;
        [SerializeField] internal Color _separatorColor = DefaultLine;

        private static Color DefaultLine => new(0.52f, 0.55f, 0.6f, 0.46f);
        private static Color DefaultRow => new(0f, 0f, 0f, 0.06f);

        internal override void ResetValues()
        {
            _lineColor = _separatorColor = DefaultLine;
            _rowColor = DefaultRow;
        }

        internal override void Refresh()
        {
            EditorApplication.RepaintHierarchyWindow();
            EditorApplication.RepaintProjectWindow();
        }
    }
}
