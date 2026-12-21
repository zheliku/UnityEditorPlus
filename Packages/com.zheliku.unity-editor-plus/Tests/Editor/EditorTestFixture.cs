using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEditorPlus.Editor.FolderStyles;
using UnityEditorPlus.Editor.Hierarchy;
using UnityEditorPlus.Editor.Inspector;
using ProjectSettings = UnityEditorPlus.Editor.Project.ProjectSettings;

namespace UnityEditorPlus.Editor.Tests
{
    // 测试用独立的内存配置，不让工程已有开关、图标上限或自定义规则影响断言。
    public abstract class EditorTestFixture
    {
        protected static string EditorFolder => AssetDatabase.GUIDToAssetPath("3b6a681dd16e42f4984e8ba37747c9b7");

#if UNITY_EDITOR_OSX
        internal const EventModifiers ActionKey = EventModifiers.Command;
#else
        internal const EventModifiers ActionKey = EventModifiers.Control;
#endif
        internal static string BranchLabel(KeyCode key) =>
            new UnityEditor.ShortcutManagement.KeyCombination(key,
                UnityEditor.ShortcutManagement.ShortcutModifiers.Action).ToString();

        private string _hierarchy;
        private string _project;
        private string _inspector;
        private List<FolderRule> _folders;

        [SetUp]
        public void UseDefaultSettings()
        {
            _hierarchy = EditorJsonUtility.ToJson(HierarchySettings.instance);
            _project = EditorJsonUtility.ToJson(ProjectSettings.instance);
            _inspector = EditorJsonUtility.ToJson(InspectorSettings.instance);
            _folders = FolderStyleSettings.instance._folders;
            FolderStyleSettings.instance._folders = FolderStyleSettings.CreateDefaults();
            FolderStyleSettings.instance.Refresh();
            HierarchySettings.instance.ResetValues();
            ProjectSettings.instance.ResetValues();
            InspectorSettings.instance.ResetValues();
            RefreshModules();
        }

        [TearDown]
        public void RestoreProjectSettings()
        {
            EditorJsonUtility.FromJsonOverwrite(_hierarchy, HierarchySettings.instance);
            EditorJsonUtility.FromJsonOverwrite(_project, ProjectSettings.instance);
            EditorJsonUtility.FromJsonOverwrite(_inspector, InspectorSettings.instance);
            FolderStyleSettings.instance._folders = _folders;
            FolderStyleSettings.instance.Refresh();
            RefreshModules();
        }

        private static void RefreshModules()
        {
            HierarchySettings.instance.Refresh();
            ProjectSettings.instance.Refresh();
            InspectorSettings.instance.Refresh();
        }

        protected static IEnumerator Capture(EditorWindow window, string name, int width)
        {
            int height = name.StartsWith("project", StringComparison.Ordinal) ? 490 : 310;
            window.position = new Rect(60, 60, width, width >= 910 ? 680 : width == 650 ? 275 : height);
            window.Focus();
            for (int i = 0; i < 8; i++)
            {
                window.Repaint();
                yield return null;
            }

            string directory = Environment.GetEnvironmentVariable("EDITORPLUS_CAPTURE");
            if (!string.IsNullOrEmpty(directory))
            {
                ProbeWindow.CaptureWindow(window, directory, name + "-" + width);
            }
        }

        protected static GameObject BuildHierarchy()
        {
            var root = new GameObject(
                "Flight Deck",
                typeof(AudioSource),
                typeof(BoxCollider),
                typeof(BoxCollider)
            );
            var pilot = new GameObject("Pilot", typeof(Rigidbody), typeof(CapsuleCollider), typeof(AudioSource));
            pilot.transform.SetParent(root.transform);
            new GameObject("Camera", typeof(Camera)).transform.SetParent(pilot.transform);
            new GameObject("Landing Light", typeof(Light)).transform.SetParent(root.transform);
            var cargo = new GameObject(
                "Cargo",
                typeof(BoxCollider),
                typeof(Rigidbody),
                typeof(AudioSource),
                typeof(SphereCollider),
                typeof(MeshRenderer)
            );
            cargo.transform.SetParent(root.transform);
            return root;
        }
    }
}
