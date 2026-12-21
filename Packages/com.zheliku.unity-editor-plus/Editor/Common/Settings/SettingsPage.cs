using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditorPlus.Editor
{
    /// <summary>各页只描述本模块的控件。序列化、撤销和布局由这里统一处理。</summary>
    internal abstract class SettingsPage<T> : SettingsProvider where T : SettingsAsset<T>
    {
        private readonly Dictionary<string, SerializedProperty> _fields = new();
        private readonly Dictionary<string, GUIContent> _labels = new();
        private GUIStyle _heading;
        private bool _isDarkTheme;
        private SerializedObject _serializedSettings;

        protected SettingsPage(string path, params string[] searchKeywords)
            : base(path, SettingsScope.Project, searchKeywords) { }

        public override void OnActivate(string searchContext, VisualElement rootElement)
        {
            if (_serializedSettings != null) OnDeactivate();
            var settings = ScriptableSingleton<T>.instance;
            settings.hideFlags &= ~HideFlags.NotEditable;
            _serializedSettings = new SerializedObject(settings);
        }

        public override void OnDeactivate()
        {
            foreach (var field in _fields.Values) field.Dispose();
            _fields.Clear();
            _serializedSettings?.Dispose();
            _serializedSettings = null;
        }

        public sealed override void OnGUI(string searchContext)
        {
            _serializedSettings.UpdateIfRequiredOrScript();
            float previousLabelWidth = EditorGUIUtility.labelWidth;
            try
            {
                // Project Settings 已经为 IMGUI 页面提供滚动区。这里按内容排版，避免嵌套滚动。
                EditorGUIUtility.labelWidth = Mathf.Clamp(EditorGUIUtility.currentViewWidth * 0.42f, 158f, 192f);
                using var resetIndent = new EditorGUI.IndentLevelScope(-EditorGUI.indentLevel);
                using (new EditorGUILayout.VerticalScope())
                {
                    DrawSettings();
                }
                if (_serializedSettings.ApplyModifiedProperties())
                {
                    ScriptableSingleton<T>.instance.Apply();
                }
            }
            finally
            {
                EditorGUIUtility.labelWidth = previousLabelWidth;
            }
        }

        protected abstract void DrawSettings();

        protected void DrawSection(string title, Action draw)
        {
            bool dark = EditorGUIUtility.isProSkin;
            if (_heading == null || _isDarkTheme != dark)
            {
                _isDarkTheme = dark;
                _heading = new GUIStyle(EditorStyles.boldLabel)
                {
                    normal = { textColor = dark ? new Color(0.45f, 0.79f, 0.88f) : new Color(0.10f, 0.36f, 0.48f) }
                };
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                Rect header = EditorGUILayout.GetControlRect(false, 22);
                GUI.Label(header, title, _heading);
                if (Event.current.type == EventType.Repaint)
                {
                    Color line = _heading.normal.textColor;
                    line.a = dark ? 0.45f : 0.28f;
                    EditorGUI.DrawRect(new Rect(header.x, header.yMax - 1, header.width, 1), line);
                }

                EditorGUILayout.Space(3);
                using var indent = new EditorGUI.IndentLevelScope();
                draw();
                EditorGUILayout.Space(3);
            }
            EditorGUILayout.Space(3);
        }

        // 仅缓存顶层字段，数组增删或撤销后不能继续持有旧元素的 SerializedProperty。
        protected SerializedProperty GetField(string name)
        {
            if (_fields.TryGetValue(name, out var field)) return field;
            field = _serializedSettings.FindProperty(name)
                ?? throw new MissingFieldException(typeof(T).Name, name);
            _fields.Add(name, field);
            return field;
        }

        protected GUIContent GetLabel(string text)
        {
            if (!_labels.TryGetValue(text, out var label))
            {
                label = new GUIContent(text);
                _labels.Add(text, label);
            }
            return label;
        }

        protected bool DrawEnableToggle(string title)
        {
            var enabled = GetField("_enabled");
            Rect row = EditorGUILayout.GetControlRect(false, 22);
            bool value = EditorGUI.ToggleLeft(row, title, enabled.boolValue, EditorStyles.boldLabel);
            if (value != enabled.boolValue) enabled.boolValue = value;
            return value;
        }

        protected bool DrawField(string name, string label)
        {
            var property = GetField(name);
            EditorGUILayout.PropertyField(property, GetLabel(label));
            return property.propertyType == SerializedPropertyType.Boolean && property.boolValue;
        }

        protected void DrawTreeOptions()
        {
            DrawField("_treeLines", "Tree Lines");
            DrawField("_alternateRows", "Alternating Rows");
            DrawField("_separators", "Row Separators");
        }

        protected void DrawFolderOptions()
        {
            DrawField("_folderColors", "Folder Colors");
            DrawField("_folderIcons", "Folder Icons");
        }

        protected void DrawRestoreButton(string title = "Restore Defaults")
        {
            EditorGUILayout.Space(6);
            using var line = new EditorGUILayout.HorizontalScope();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(title, EditorStyles.miniButton))
            {
                ScriptableSingleton<T>.instance.RestoreDefaults();
                _serializedSettings.Update();
            }
        }
    }
}
