using UnityEditor;
using UnityEngine;

namespace UnityEditorPlus.Editor.FolderStyles
{
    internal sealed class FolderStyleSettingsProvider : SettingsPage<FolderStyleSettings>
    {
        private static readonly GUIContent[] s_matchModes = { new("Name"), new("Folder") };

        internal FolderStyleSettingsProvider() : base(SettingsPaths.Styles,
            "Editor Plus", "Rules", "Subfolders", "Icons", "Colors", "Folder Styles") { }

        [SettingsProvider]
        private static SettingsProvider CreateProvider() => new FolderStyleSettingsProvider();

        protected override void DrawSettings()
        {
            DrawSection("Folder Rules", DrawFolderRules);
            DrawRestoreButton("Restore Default Folders");
        }

        private void DrawFolderRules()
        {
            using var outer = new EditorGUILayout.HorizontalScope();
            GUILayout.Space(15);
            using var list = new EditorGUILayout.VerticalScope();
            using var level = new EditorGUI.IndentLevelScope(-EditorGUI.indentLevel);
            var folders = GetField(nameof(FolderStyleSettings._folders));
            var rules = FolderStyleSettings.instance._folders;

            // 整个列表共用 Project Settings 的滚动区。数量随用户添加、删除规则而改变。
            int count = folders.arraySize;
            for (int i = 0; i < count; i++)
            {
                using var rule = folders.GetArrayElementAtIndex(i);
                if (!DrawRule(rule, rules[i]))
                {
                    GUIUtility.keyboardControl = 0;
                    folders.DeleteArrayElementAtIndex(i);
                    break;
                }
            }

            if (GUILayout.Button("Add Folder Rule", EditorStyles.miniButton))
            {
                AppendEmptyRule(folders);
            }
        }

        private static void AppendEmptyRule(SerializedProperty folders)
        {
            GUIUtility.keyboardControl = 0;
            int index = folders.arraySize++;
            using var rule = folders.GetArrayElementAtIndex(index);
            // Unity 扩容时会复制末项，包括自定义贴图和 GUID。
            using var name = rule.FindPropertyRelative(nameof(FolderRule._name));
            using var guid = rule.FindPropertyRelative(nameof(FolderRule._guid));
            using var byFolder = rule.FindPropertyRelative(nameof(FolderRule._byFolder));
            using var color = rule.FindPropertyRelative(nameof(FolderRule._color));
            using var recursive = rule.FindPropertyRelative(nameof(FolderRule._recursive));
            using var icon = rule.FindPropertyRelative(nameof(FolderRule._icon));
            name.stringValue = "";
            guid.stringValue = "";
            byFolder.boolValue = false;
            color.colorValue = Color.white;
            recursive.boolValue = false;
            icon.objectReferenceValue = null;
        }

        /// <summary>同一行绘制预览、匹配方式、目标和颜色。展开后显示图标与继承选项。</summary>
        /// <returns>用户点击移除按钮时返回 false。</returns>
        private bool DrawRule(SerializedProperty rule, FolderRule folderRule)
        {
            Rect row = EditorGUILayout.GetControlRect();
            bool expanded = EditorGUI.Foldout(new Rect(row.x, row.y, 15, row.height), rule.isExpanded, "");
            if (expanded != rule.isExpanded) rule.isExpanded = expanded;
            if (Event.current.type == EventType.Repaint)
            {
                var preview = new Rect(row.x + 15, row.y, 18, 18);
                FolderIcon.Draw(preview, folderRule);
            }

            row.xMin += 36;
            var modeRect = new Rect(row.x, row.y, 65, row.height);
            // 重绘时直接读取规则。只有编辑才查找子属性，写入仍统一走 SerializedObject 和 Undo。
            bool matchByFolder = EditorGUI.Popup(modeRect, folderRule._byFolder ? 1 : 0, s_matchModes) == 1;
            if (matchByFolder != folderRule._byFolder)
            {
                using var byFolder = rule.FindPropertyRelative(nameof(FolderRule._byFolder));
                byFolder.boolValue = matchByFolder;
            }

            row.xMin += 69;
            if (GUI.Button(new Rect(row.xMax - 20, row.y, 20, row.height), "−", EditorStyles.miniButton))
            {
                return false;
            }

            row.xMax -= 24;
            var colorRect = new Rect(row.xMax - 46, row.y, 46, row.height);
            EditorGUI.BeginChangeCheck();
            Color tint = EditorGUI.ColorField(colorRect, folderRule._color);
            if (EditorGUI.EndChangeCheck())
            {
                using var color = rule.FindPropertyRelative(nameof(FolderRule._color));
                color.colorValue = tint;
            }

            row.xMax -= 50;
            if (matchByFolder) DrawFolderTarget(row, rule, folderRule._guid);
            else DrawNameTarget(row, rule, folderRule._name);
            if (expanded) DrawRuleOptions(rule, folderRule.Icon);
            return true;
        }

        private static void DrawNameTarget(Rect row, SerializedProperty rule, string currentName)
        {
            EditorGUI.BeginChangeCheck();
            string value = EditorGUI.TextField(row, currentName ?? string.Empty);
            if (!EditorGUI.EndChangeCheck()) return;

            using var name = rule.FindPropertyRelative(nameof(FolderRule._name));
            name.stringValue = value;
        }

        private static void DrawFolderTarget(Rect row, SerializedProperty rule, string currentGuid)
        {
            string currentPath = string.IsNullOrEmpty(currentGuid) ? null : AssetDatabase.GUIDToAssetPath(currentGuid);
            var current = string.IsNullOrEmpty(currentPath)
                ? null
                : AssetDatabase.LoadAssetAtPath<DefaultAsset>(currentPath);
            EditorGUI.BeginChangeCheck();
            var folder = EditorGUI.ObjectField(row, current, typeof(DefaultAsset), false);
            if (!EditorGUI.EndChangeCheck()) return;

            string path = AssetDatabase.GetAssetPath(folder);
            if (folder != null && !AssetDatabase.IsValidFolder(path)) return;

            using var guid = rule.FindPropertyRelative(nameof(FolderRule._guid));
            guid.stringValue = folder == null ? "" : AssetDatabase.AssetPathToGUID(path);
        }

        private void DrawRuleOptions(SerializedProperty rule, Texture2D displayedIcon)
        {
            using var indent = new EditorGUI.IndentLevelScope(2);
            using var icon = rule.FindPropertyRelative(nameof(FolderRule._icon));
            using var recursive = rule.FindPropertyRelative(nameof(FolderRule._recursive));
            EditorGUI.BeginChangeCheck();
            var selected = EditorGUI.ObjectField(
                EditorGUILayout.GetControlRect(),
                "Icon",
                displayedIcon,
                typeof(Texture2D),
                false
            );
            if (EditorGUI.EndChangeCheck())
            {
                icon.objectReferenceValue = selected;
            }

            EditorGUILayout.PropertyField(recursive, GetLabel("Subfolders"));
        }
    }
}
