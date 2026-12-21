using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditorPlus.Editor
{
    /// <summary>只向鼠标所在的树窗口发送按键。鼠标在其他区域时，已聚焦的树可操作选中项。</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class TreeShortcutRouter
    {
        internal delegate bool Handler(EditorWindow window, Vector2? pointer, TreeCommand command);

        private static readonly Dictionary<Type, (Func<TreeShortcuts> ReadKeys, Handler Execute)> s_handlers = new();

        // 已禁用的树也要参与悬停判定，否则按键可能错误地落到另一个已聚焦的窗口。
        private static readonly HashSet<Type> s_treeWindows = new();
        private static readonly FieldInfo s_globalEvent = typeof(EditorApplication).GetField(
            "globalEventHandler", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly EditorApplication.CallbackFunction s_onEvent = OnEvent;
        private static readonly MethodInfo s_getPointer = typeof(VisualElement).Assembly
            .GetType("UnityEngine.UIElements.PointerDeviceState")?.GetMethod("GetPointerPosition",
                BindingFlags.Static | BindingFlags.Public, null, new[] { typeof(int), typeof(ContextType) }, null);
        private static KeyCode s_heldKey;

        internal static void Configure(Type windowType, Func<TreeShortcuts> readKeys, Handler execute)
        {
            if (windowType == null || s_globalEvent?.FieldType != typeof(EditorApplication.CallbackFunction)) return;
            s_treeWindows.Add(windowType);
            bool wasActive = s_handlers.Count > 0;
            if (readKeys != null && readKeys()._enabled) s_handlers[windowType] = (readKeys, execute);
            else s_handlers.Remove(windowType);

            // Unity 的窗口级按键回调没有跨版本公共入口。只增删自己的委托，保留其他扩展的顺序。
            s_heldKey = KeyCode.None;
            bool active = s_handlers.Count > 0;
            if (active == wasActive) return;
            EditorApplication.focusChanged -= ResetHeldKey;
            if (active) EditorApplication.focusChanged += ResetHeldKey;
            var existing = (Delegate)s_globalEvent.GetValue(null);
            s_globalEvent.SetValue(null, active
                ? Delegate.Combine(s_onEvent, existing)
                : Delegate.Remove(existing, s_onEvent));
        }

        private static void ResetHeldKey(bool _) => s_heldKey = KeyCode.None;

        private static void OnEvent()
        {
            var key = Event.current;
            if (key == null) return;
            if (key.rawType == EventType.KeyUp && key.keyCode == s_heldKey) s_heldKey = KeyCode.None;
            if (key.type != EventType.KeyDown || key.keyCode == KeyCode.None || GUIUtility.hotControl != 0) return;

            var focused = EditorWindow.focusedWindow;
            var hovered = EditorWindow.mouseOverWindow;
            var window = hovered != null && s_treeWindows.Contains(hovered.GetType()) ? hovered : focused;
            if (window == null || !TryMatch(window, key, out var execute, out var command)) return;
            if (EditorGUIUtility.editingTextField || IsTyping(focused)) return;
            if (key.keyCode == s_heldKey)
            {
                key.Use();
                return;
            }

            if (Execute(window, null, key, execute, command))
            {
                s_heldKey = key.keyCode;
                key.Use();
            }
        }

        private static bool IsTyping(EditorWindow window)
        {
            if (window == null) return false;
            var focused = window.rootVisualElement.focusController?.focusedElement as VisualElement;
            return focused is TextField or TextElement || focused?.GetFirstAncestorOfType<TextField>() != null;
        }

        internal static Vector2 GetPointer(EditorWindow window, Event key)
        {
            // 键盘焦点可能在另一窗口。编辑器面板记录的指针位置采用当前悬停窗口的坐标。
            object point = s_getPointer?.Invoke(null, new object[] { PointerId.mousePointerId, ContextType.Editor });
            Vector2 panelPoint = point switch
            {
                Vector2 position => position,
                Vector3 position => position,
                _ => GUIUtility.GUIToScreenPoint(key.mousePosition) - window.position.position
            };
            return window.rootVisualElement.WorldToLocal(panelPoint);
        }

        private static bool TryMatch(EditorWindow window, Event key, out Handler execute, out TreeCommand command)
        {
            // Undo、反序列化和恢复默认都可能替换嵌套对象，按键时读取当前模块的设置。
            command = default;
            s_handlers.TryGetValue(window.GetType(), out var handler);
            execute = handler.Execute;
            return execute != null && handler.ReadKeys().TryGetCommand(key, out command);
        }

        internal static bool TryExecute(EditorWindow window, Vector2? pointer, Event key) =>
            TryMatch(window, key, out var execute, out var command) && Execute(window, pointer, key, execute, command);

        private static bool Execute(EditorWindow window, Vector2? pointer, Event key, Handler execute,
            TreeCommand command)
        {
            try
            {
                if (!pointer.HasValue && window == EditorWindow.mouseOverWindow)
                {
                    pointer = GetPointer(window, key);
                }
                return execute(window, pointer, command);
            }
            catch (Exception exception) when (exception is TargetInvocationException or AmbiguousMatchException
                or MemberAccessException or TargetException)
            {
                // 内部树接口变更时只停用当前窗口类型，避免每次按键重复报错。
                Configure(window.GetType(), null, null);
                Debug.LogWarning($"Editor Plus disabled {window.GetType().Name} shortcuts. " +
                    exception.GetBaseException().Message);
                return false;
            }
        }
    }
}
