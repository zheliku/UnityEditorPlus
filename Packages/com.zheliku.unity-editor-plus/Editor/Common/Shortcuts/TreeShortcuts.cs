using System;
using UnityEditor.ShortcutManagement;
using UnityEngine;

namespace UnityEditorPlus.Editor
{
    internal enum TreeCommand
    {
        Toggle,
        ToggleBranch
    }

    /// <summary>保留旧版 _toggle._key 的序列化路径。分支命令始终共用这个主键。</summary>
    [Serializable]
    internal sealed class TreeShortcuts
    {
        [Serializable]
        internal struct Binding
        {
            [SerializeField] internal KeyCode _key;
        }

        [SerializeField] internal bool _enabled = true;
        [SerializeField] internal Binding _toggle = new() { _key = KeyCode.E };
        [SerializeField] internal ShortcutModifiers _branchModifiers = ShortcutModifiers.Action;

        internal KeyCode Key => _toggle._key;

        // 兼容没有该字段的设置。分支至少有一个修饰键，不能和单层操作重合。
        internal ShortcutModifiers BranchModifiers => _branchModifiers == ShortcutModifiers.None
            ? ShortcutModifiers.Action : _branchModifiers;

        internal bool TryGetCommand(Event input, out TreeCommand command)
        {
            command = TreeCommand.Toggle;
            if (!_enabled || input.type != EventType.KeyDown || Key == KeyCode.None || input.keyCode != Key)
                return false;

            var modifiers = GetModifiers(input.modifiers);
            if (modifiers == ShortcutModifiers.None) return true;
            if (modifiers != BranchModifiers) return false;
            command = TreeCommand.ToggleBranch;
            return true;
        }

        // Action 在 macOS 上是 Command，在其他平台上是 Ctrl。忽略 CapsLock、NumLock。
        internal static ShortcutModifiers GetModifiers(EventModifiers input)
        {
            ShortcutModifiers result = ShortcutModifiers.None;
            if ((input & EventModifiers.Shift) != 0) result |= ShortcutModifiers.Shift;
            if ((input & EventModifiers.Alt) != 0) result |= ShortcutModifiers.Alt;
#if UNITY_EDITOR_OSX
            if ((input & EventModifiers.Command) != 0) result |= ShortcutModifiers.Action;
            if ((input & EventModifiers.Control) != 0) result |= ShortcutModifiers.Control;
#else
            if ((input & EventModifiers.Control) != 0) result |= ShortcutModifiers.Action;
            if ((input & EventModifiers.Command) != 0) result |= ShortcutModifiers.Control;
#endif
            return result;
        }
    }
}
