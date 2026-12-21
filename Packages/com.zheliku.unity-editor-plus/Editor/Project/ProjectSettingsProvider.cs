using UnityEditor;
using UnityEngine.UIElements;

namespace UnityEditorPlus.Editor.Project
{
    internal sealed class ProjectSettingsProvider : SettingsPage<ProjectSettings>
    {
        private readonly TreeShortcutFields _shortcutFields = new();

        internal ProjectSettingsProvider() : base(SettingsPaths.Root + "/Project",
            "Editor Plus", "Project", "Tree Lines", "Alternate Rows", "Separators",
            "Folder Styles", "Icons", "Colors", "Shortcuts", "Expand", "Collapse") { }

        [SettingsProvider]
        private static SettingsProvider CreateProvider() => new ProjectSettingsProvider();

        public override void OnActivate(string searchContext, VisualElement rootElement)
        {
            base.OnActivate(searchContext, rootElement);
            _shortcutFields.OnActivate();
        }

        public override void OnDeactivate()
        {
            _shortcutFields.OnDeactivate();
            base.OnDeactivate();
        }

        protected override void DrawSettings()
        {
            bool enabled = DrawEnableToggle("Enable Project");
            using (new EditorGUI.DisabledScope(!enabled))
            {
                DrawSection("Tree", DrawTreeOptions);
                DrawSection("Folders", DrawFolderOptions);
                DrawSection("Shortcuts", DrawShortcuts);
            }
            DrawRestoreButton();
        }

        private void DrawShortcuts() =>
            _shortcutFields.Draw(GetField(nameof(ProjectSettings._shortcuts)), ProjectSettings.instance._shortcuts);
    }
}
