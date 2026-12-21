using UnityEditor;
using UnityEngine.UIElements;
using UnityEngine;

namespace UnityEditorPlus.Editor.Hierarchy
{
    internal sealed class HierarchySettingsProvider : SettingsPage<HierarchySettings>
    {
        private readonly TreeShortcutFields _shortcutFields = new();

        internal HierarchySettingsProvider() : base(SettingsPaths.Root + "/Hierarchy",
            "Editor Plus", "Hierarchy", "Tree Lines", "Alternate Rows", "Separators",
            "Components", "Active Toggle", "Icon Limit", "Leading Icons", "Shortcuts", "Expand", "Collapse") { }

        [SettingsProvider]
        private static SettingsProvider CreateProvider() => new HierarchySettingsProvider();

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
            bool enabled = DrawEnableToggle("Enable Hierarchy");
            using (new EditorGUI.DisabledScope(!enabled))
            {
                DrawSection("Tree", DrawHierarchyTree);
                DrawSection("Components", DrawComponentOptions);
                DrawSection("GameObject", DrawGameObjectOptions);
                DrawSection("Shortcuts", DrawShortcuts);
            }
            DrawRestoreButton();
        }

        private void DrawHierarchyTree()
        {
            if (!HierarchyEnhancement.SupportsToolkitHierarchy)
            {
                DrawTreeOptions();
                return;
            }

            DrawField(nameof(HierarchySettings._treeLines), "Tree Lines");
            DrawField(nameof(HierarchySettings._alternateRows), "Classic Stripes");
            DrawField(nameof(HierarchySettings._tintToolkitRows), "Tint Native Stripes");
            DrawField(nameof(HierarchySettings._separators), "Row Separators");
        }

        private void DrawShortcuts() =>
            _shortcutFields.Draw(GetField(nameof(HierarchySettings._shortcuts)), HierarchySettings.instance._shortcuts);

        private void DrawGameObjectOptions()
        {
            DrawField(nameof(HierarchySettings._activeToggle), "Active Toggle");
            DrawField(nameof(HierarchySettings._hideLeadingIcons), "Hide Object Icons");
        }

        private void DrawComponentOptions()
        {
            bool showIcons = DrawField(nameof(HierarchySettings._components), "Component Icons");
            using var disabled = new EditorGUI.DisabledScope(!showIcons);
            using var child = new EditorGUI.IndentLevelScope();
            var limit = GetField(nameof(HierarchySettings._maxIcons));
            Rect row = EditorGUILayout.GetControlRect();
            if (Event.current.type == EventType.Repaint)
            {
                Rect label = EditorGUI.IndentedRect(row);
                Color line = EditorGUIUtility.isProSkin
                    ? new Color(0.46f, 0.46f, 0.46f) : new Color(0.55f, 0.55f, 0.55f);
                float x = label.x - 8f;
                EditorGUI.DrawRect(new Rect(x, row.y - 1, 1, row.height * 0.5f + 1), line);
                EditorGUI.DrawRect(new Rect(x, row.center.y, 6, 1), line);
            }
            EditorGUI.PropertyField(row, limit, GetLabel("Icon Limit"));
        }
    }
}
