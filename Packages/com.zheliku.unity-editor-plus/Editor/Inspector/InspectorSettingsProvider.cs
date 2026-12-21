using UnityEditor;

namespace UnityEditorPlus.Editor.Inspector
{
    internal sealed class InspectorSettingsProvider : SettingsPage<InspectorSettings>
    {
        internal InspectorSettingsProvider() : base(SettingsPaths.Root + "/Inspector",
            "Editor Plus", "Inspector", "Folder Styles", "Icons", "Colors") { }

        [SettingsProvider]
        private static SettingsProvider CreateProvider() => new InspectorSettingsProvider();

        protected override void DrawSettings()
        {
            bool enabled = DrawEnableToggle("Enable Inspector");
            using (new EditorGUI.DisabledScope(!enabled))
            {
                DrawSection("Folders", DrawFolderOptions);
            }
            DrawRestoreButton();
        }
    }
}
