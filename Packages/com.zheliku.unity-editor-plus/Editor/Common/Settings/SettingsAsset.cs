using System.IO;
using UnityEditor;
using UnityEngine;

namespace UnityEditorPlus.Editor
{
    /// <summary>仅让用户的编辑和撤销进入版本管理。窗口重绘不保存配置。</summary>
    internal abstract class SettingsAsset<T> : ScriptableSingleton<T> where T : SettingsAsset<T>
    {
        [System.NonSerialized] private string _savedState;

        protected void OnEnable()
        {
            hideFlags &= ~HideFlags.NotEditable;
            _savedState = EditorJsonUtility.ToJson(this);
            EditorUtility.ClearDirty(this);
            Undo.undoRedoPerformed += OnUndoRedo;
        }

        protected void OnDisable() => Undo.undoRedoPerformed -= OnUndoRedo;

        private void OnUndoRedo()
        {
            // Unity 创建临时单例也可能设置脏标志。其他物体的撤销不能生成配置文件。
            if (!EditorUtility.IsDirty(this)) return;
            string state = EditorJsonUtility.ToJson(this);
            if (_savedState == state)
            {
                EditorUtility.ClearDirty(this);
                return;
            }

            SaveAndRefresh(state);
        }

        internal void Apply() => SaveAndRefresh(EditorJsonUtility.ToJson(this));

        private void SaveAndRefresh(string state)
        {
            Directory.CreateDirectory(SettingsPaths.Directory);
            Save(true);
            _savedState = state;
            EditorUtility.ClearDirty(this);
            Refresh();
        }

        internal void RestoreDefaults()
        {
            Undo.RegisterCompleteObjectUndo(this, "Restore Editor Plus Defaults");
            ResetValues();
            Apply();
        }

        internal abstract void Refresh();
        internal abstract void ResetValues();
    }

    internal static class SettingsPaths
    {
        internal const string Directory = "ProjectSettings/EditorPlus/";
        internal const string Root = "Project/Editor Plus";
        internal const string Styles = Root + "/Folder Styles";
    }
}
