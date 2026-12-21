using System;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace UnityEditorPlus.Editor
{
    /// <summary>录制和手输共用一个主键。分支下拉框直接预览完整组合。</summary>
    internal sealed class TreeShortcutFields
    {
        private static readonly ShortcutModifiers[] s_branchModifiers =
        {
            ShortcutModifiers.Action,
            ShortcutModifiers.Shift,
            ShortcutModifiers.Alt,
            ShortcutModifiers.Action | ShortcutModifiers.Alt,
            ShortcutModifiers.Action | ShortcutModifiers.Shift,
            ShortcutModifiers.Alt | ShortcutModifiers.Shift,
            ShortcutModifiers.Action | ShortcutModifiers.Alt | ShortcutModifiers.Shift
        };

        private readonly GUIContent _enableLabel = new("Enable Shortcuts");
        private readonly GUIContent _toggleLabel = new("Toggle Row",
            "Type a key name (E, F8, Space) and press Enter, or record a key. Clear the field to unbind.");
        private readonly GUIContent _branchLabel = new("Toggle Branch", "Toggle the same row and all its descendants.");
        private readonly GUIContent _listeningLabel = new("Press…", "Esc cancels. Delete or Backspace clears.");
        private readonly GUIContent _recordLabel = new("Record", "Press a key or a branch combination. Esc cancels.");
        private readonly GUIContent[] _branchLabels = new GUIContent[s_branchModifiers.Length];
        private bool _recording;
        private string _warning;
        private string _keyText;
        private KeyCode _displayedKey;
        private ShortcutModifiers _displayedModifiers;
        private string _branchConflict;

        internal void OnActivate()
        {
            ShortcutManager.instance.activeProfileChanged += OnProfileChanged;
            ShortcutManager.instance.shortcutBindingChanged += OnBindingChanged;
        }

        internal void OnDeactivate()
        {
            ShortcutManager.instance.activeProfileChanged -= OnProfileChanged;
            ShortcutManager.instance.shortcutBindingChanged -= OnBindingChanged;
            StopRecording();
            _keyText = null;
        }

        private void OnProfileChanged(ActiveProfileChangedEventArgs _) => _keyText = null;
        private void OnBindingChanged(ShortcutBindingChangedEventArgs _) => _keyText = null;

        private void StopRecording()
        {
            _recording = false;
            _warning = null;
        }

        internal void Draw(SerializedProperty property, TreeShortcuts shortcuts)
        {
            bool enabled = EditorGUILayout.Toggle(_enableLabel, shortcuts._enabled);
            if (enabled != shortcuts._enabled)
            {
                using var toggle = property.FindPropertyRelative(nameof(TreeShortcuts._enabled));
                toggle.boolValue = enabled;
            }
            using var disabled = new EditorGUI.DisabledScope(!enabled);
            if (!GUI.enabled) StopRecording();

            UpdateLabels(shortcuts.Key, shortcuts.BranchModifiers);
            Rect row = GetShortcutFieldRect(_toggleLabel);
            using (new EditorGUI.IndentLevelScope(-EditorGUI.indentLevel))
                DrawKeyField(property, row);

            using (new EditorGUI.DisabledScope(shortcuts.Key == KeyCode.None))
            {
                Rect branch = GetShortcutFieldRect(_branchLabel);
                using var indent = new EditorGUI.IndentLevelScope(-EditorGUI.indentLevel);
                int index = Array.IndexOf(s_branchModifiers, shortcuts.BranchModifiers);
                int selected = EditorGUI.Popup(branch, index, _branchLabels);
                if (selected != index && selected >= 0)
                {
                    StopRecording();
                    SetModifiers(property, s_branchModifiers[selected]);
                }
            }

            if (_warning != null) EditorGUILayout.HelpBox(_warning, MessageType.Warning);
            else if (_branchConflict != null && GUI.enabled) EditorGUILayout.HelpBox(_branchConflict, MessageType.Info);
        }

        private static Rect GetShortcutFieldRect(GUIContent label)
        {
            Rect rect = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), label);
            rect.width = Mathf.Min(rect.width, 210f);
            return rect;
        }

        private void DrawKeyField(SerializedProperty property, Rect row)
        {
            var input = Event.current;
            Rect button = row;
            button.xMin = row.xMax - Mathf.Min(70f, row.width * 0.5f);
            row.xMax = button.xMin - 4f;
            if (_recording && input.type == EventType.MouseDown && !button.Contains(input.mousePosition))
                StopRecording();

            EditorGUI.BeginChangeCheck();
            string text = EditorGUI.DelayedTextField(row, _keyText);
            if (EditorGUI.EndChangeCheck())
            {
                StopRecording();
                if (TryParseKey(text, out var key)) SetKey(property, key);
                else _warning = "Enter one key name such as K, F8 or Space. Arrow keys are reserved for navigation.";
            }

            int id = GUIUtility.GetControlID(FocusType.Keyboard, button);
            if (GUI.Button(button, _recording ? _listeningLabel : _recordLabel, EditorStyles.miniButton))
            {
                _recording = !_recording;
                _warning = null;
                GUIUtility.keyboardControl = _recording ? id : 0;
            }
            if (_recording && GUIUtility.keyboardControl != id) StopRecording();
            if (_recording && input.type == EventType.KeyDown) RecordKey(property, input);
        }

        private void UpdateLabels(KeyCode key, ShortcutModifiers modifiers)
        {
            if (_keyText != null && _displayedKey == key && _displayedModifiers == modifiers) return;
            _displayedKey = key;
            _displayedModifiers = modifiers;
            _keyText = key == KeyCode.None ? "" : key.ToString();
            for (int i = 0; i < s_branchModifiers.Length; i++)
            {
                string label = key == KeyCode.None
                    ? "Unbound" : new KeyCombination(key, s_branchModifiers[i]).ToString();
                _branchLabels[i] = new GUIContent(label);
            }
            _branchConflict = key == KeyCode.None ? null : FindBranchConflict(new KeyCombination(key, modifiers));
        }

        // 同一组合可能只在其他窗口生效，因此只提示，不抢占或修改 Unity 的绑定。
        private static string FindBranchConflict(KeyCombination branch)
        {
            var manager = ShortcutManager.instance;
            foreach (string id in manager.GetAvailableShortcutIds())
            {
                foreach (var combination in manager.GetShortcutBinding(id).keyCombinationSequence)
                {
                    if (combination.Equals(branch))
                        return $"{branch} is also assigned to {id}. Its scope may differ.";
                }
            }
            return null;
        }

        internal static bool TryParseKey(string text, out KeyCode key)
        {
            key = KeyCode.None;
            if (string.IsNullOrWhiteSpace(text)) return true;
            text = text.Trim();
            if (text.Length == 1 && text[0] >= '0' && text[0] <= '9') text = "Alpha" + text;
            return char.IsLetter(text[0]) && text.IndexOf(',') < 0 &&
                Enum.TryParse(text, true, out key) && Enum.IsDefined(typeof(KeyCode), key) && IsBindable(key);
        }

        private static bool IsBindable(KeyCode key) =>
            key > KeyCode.None && key < KeyCode.Mouse0 &&
            key is not (KeyCode.Escape or KeyCode.Delete or KeyCode.Backspace or
                KeyCode.LeftArrow or KeyCode.RightArrow or KeyCode.UpArrow or KeyCode.DownArrow or
                >= KeyCode.Numlock and <= KeyCode.AltGr);

        private void RecordKey(SerializedProperty property, Event input)
        {
            var key = input.keyCode;
            var modifiers = TreeShortcuts.GetModifiers(input.modifiers);
            input.Use();
            if (key == KeyCode.None || key is >= KeyCode.RightShift and <= KeyCode.AltGr) return;

            GUIUtility.keyboardControl = 0;
            StopRecording();
            if (key == KeyCode.Escape) return;
            if (key is KeyCode.Delete or KeyCode.Backspace)
            {
                SetKey(property, KeyCode.None);
                return;
            }
            bool hasModifiers = modifiers != ShortcutModifiers.None;
            if (!IsBindable(key) || (hasModifiers && Array.IndexOf(s_branchModifiers, modifiers) < 0))
            {
                _warning = "Choose a keyboard key. Arrow keys are reserved for navigation.";
                return;
            }
            SetKey(property, key);
            if (hasModifiers) SetModifiers(property, modifiers);
        }

        private static void SetKey(SerializedProperty property, KeyCode key)
        {
            using var toggle = property.FindPropertyRelative(nameof(TreeShortcuts._toggle));
            using var code = toggle.FindPropertyRelative(nameof(TreeShortcuts.Binding._key));
            code.intValue = (int)key;
        }

        private static void SetModifiers(SerializedProperty property, ShortcutModifiers modifiers)
        {
            using var value = property.FindPropertyRelative(nameof(TreeShortcuts._branchModifiers));
            value.intValue = (int)modifiers;
        }
    }
}
