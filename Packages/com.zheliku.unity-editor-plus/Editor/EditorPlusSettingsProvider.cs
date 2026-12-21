using UnityEditor;
using UnityEngine;
using UnityEditorPlus.Editor.Hierarchy;
using UnityEditorPlus.Editor.Inspector;

namespace UnityEditorPlus.Editor
{
    internal sealed class EditorPlusSettingsProvider : SettingsPage<GeneralSettings>
    {
        // 从 Assets 导入时没有 UPM 清单。发布工具会校验此版本与 package.json 一致。
        internal const string Version = "0.1.0";

        internal EditorPlusSettingsProvider() : base(SettingsPaths.Root,
            "Editor Plus", "Modules", "Appearance", "Colors", "Hierarchy", "Project", "Inspector") { }

        [SettingsProvider]
        private static SettingsProvider CreateProvider() => new EditorPlusSettingsProvider();

        protected override void DrawSettings()
        {
            DrawSection("Modules", DrawModules);
            DrawSection("Appearance", DrawAppearance);
            DrawSection("About", DrawAbout);
        }

        private static void DrawModules()
        {
            var hierarchy = HierarchySettings.instance;
            var project = Project.ProjectSettings.instance;
            var inspector = InspectorSettings.instance;
            DrawModuleToggle("Hierarchy", hierarchy, ref hierarchy._enabled);
            DrawModuleToggle("Project", project, ref project._enabled);
            DrawModuleToggle("Inspector", inspector, ref inspector._enabled);
        }

        // 首页只编辑布尔开关，无需在每次重绘时创建三组 SerializedObject 和 SerializedProperty。
        private static void DrawModuleToggle<T>(string name, SettingsAsset<T> settings, ref bool enabled)
            where T : SettingsAsset<T>
        {
            bool next = EditorGUILayout.Toggle(name, enabled);
            if (next == enabled) return;

            Undo.RecordObject(settings, "Toggle Editor Plus " + name);
            enabled = next;
            settings.Apply();
        }

        private void DrawAppearance()
        {
            DrawField(nameof(GeneralSettings._lineColor), "Tree Line Color");
            DrawField(nameof(GeneralSettings._rowColor), "Alternate Row Color");
            DrawField(nameof(GeneralSettings._separatorColor), "Separator Color");
            DrawRestoreButton("Restore Colors");
        }

        private static void DrawAbout()
        {
            const string url = "https://github.com/zheliku/UnityEditorPlus";
            EditorGUILayout.LabelField("Unity Editor Plus", Version);
            using var line = new EditorGUILayout.HorizontalScope();
            GUILayout.Space(15);
            if (GUILayout.Button("Documentation", EditorStyles.miniButton, GUILayout.Width(115)))
                Application.OpenURL(url + "#readme");
            if (GUILayout.Button("GitHub", EditorStyles.miniButton, GUILayout.Width(74)))
                Application.OpenURL(url);
        }
    }
}
