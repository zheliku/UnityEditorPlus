using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEditorPlus.Editor.FolderStyles;
using UnityEditorPlus.Editor.Hierarchy;
using UnityEditorPlus.Editor.Inspector;
using UnityEditorPlus.Editor.Project;

namespace UnityEditorPlus.Editor.Tests
{
    public sealed class SettingsTests : EditorTestFixture
    {
        [TestCase(1f)]
        [TestCase(1.25f)]
        [TestCase(1.5f)]
        [TestCase(1.75f)]
        [TestCase(2f)]
        public void DescendantsShareTheSameGuideAtEveryDepth(float scale)
        {
            const float origin = 53f;
            const float step = 14f;
            for (int depth = 2; depth <= 12; depth++)
            {
                float offset = Mathf.Ceil(depth * step * scale) / scale;
                var layout = TreeGuideLayout.FromToolkitRow(origin + offset, offset, depth, scale);
                var classic = TreeGuideLayout.FromClassicRow(origin + depth * step + 8f, scale);
                for (int level = 1; level < depth; level++)
                {
                    float x = layout.GetAncestorX(depth - level);
                    float expected = Mathf.Ceil(origin * scale) - 1f + Mathf.Ceil(level * step * scale);
                    Assert.That(x * scale, Is.EqualTo(expected).Within(0.001f));
                    float classicPixel = classic.GetAncestorX(depth - level) * scale;
                    Assert.That(classicPixel, Is.EqualTo(Mathf.Floor((origin + level * step) * scale)).Within(0.001f));
                }
                Assert.That(layout.MaxDistance, Is.EqualTo(depth));
            }
        }

        [TestCase(119, 35, 4)]
        [TestCase(119, 64, 3)]
        [TestCase(130, 212, 4)]
        [TestCase(48, 94, 0)]
        [TestCase(350, 60, 6)]
        [TestCase(182, 900, 6)]
        [TestCase(180, 900, 5)]
        public void LongNamesAndNativeColumnsLimitComponentSlots(int available, int name, int expected)
        {
            Assert.That(HierarchyDrawer.CalculateVisibleSlotCount(6, available, name), Is.EqualTo(expected));
        }

        [Test]
        public void DefaultRulesHaveUniqueNamesAndLocalArtwork()
        {
            var rules = FolderStyleSettings.CreateDefaults();
            Assert.That(rules.Count, Is.EqualTo(30));
            Assert.That(rules.Select(rule => rule._name).Distinct().Count(), Is.EqualTo(30));
            foreach (var rule in rules)
            {
                Assert.That(rule.Icon, Is.Not.Null, rule._name);
                Assert.That(AssetDatabase.GetAssetPath(rule.Icon),
                    Does.StartWith(EditorFolder + "/FolderStyles/Icons/"));
            }
        }

        [Test]
        public void DirectoryRulesFollowIdentityAndNearestAncestor()
        {
            var rules = FolderStyleSettings.instance._folders;
            var parent = new FolderRule("EP-Parent", 9, 9, 9) { _recursive = true };
            var name = new FolderRule("EP-Depot", 2, 3, 4);
            var exact = new FolderRule("EP-Depot", 1, 1, 1) { _byFolder = true, _guid = "identity" };
            var duplicate = new FolderRule("EP-Depot", 3, 3, 3);
            int count = rules.Count;
            rules.AddRange(new[] { parent, name, exact, duplicate });
            FolderStyleResolver.Invalidate();
            try
            {
                Assert.That(FolderStyleResolver.Match("Assets/EP-Depot", "identity"), Is.SameAs(exact));
                Assert.That(FolderStyleResolver.Match("Assets/Other/ep-depot", "other"), Is.SameAs(name));
                Assert.That(FolderStyleResolver.Match("Assets/Moved", "identity"), Is.SameAs(exact));
                const string child = "Assets/EP-Parent/EP-Depot/Child";
                Assert.That(FolderStyleResolver.Match(child, "child"), Is.SameAs(parent));
                duplicate._recursive = true;
                FolderStyleSettings.instance.Refresh();
                Assert.That(FolderStyleResolver.Match(child, "child"), Is.SameAs(duplicate));
                name._recursive = true;
                FolderStyleSettings.instance.Refresh();
                Assert.That(FolderStyleResolver.Match(child, "child"), Is.SameAs(name));
            }
            finally
            {
                rules.RemoveRange(count, 4);
                FolderStyleResolver.Invalidate();
            }
        }

        [Test]
        public void MatchingHandlesPrefixesAndNonAsciiNames()
        {
            var rules = FolderStyleSettings.instance._folders;
            int first = rules.Count;
            var folder = new FolderRule("场景-Été", 24, 88, 98) { _recursive = true };
            rules.Add(new FolderRule("场景", 12, 21, 33));
            rules.Add(folder);
            rules.Add(new FolderRule("场景-Été2", 12, 21, 33));
            FolderStyleResolver.Invalidate();
            try
            {
                Assert.That(FolderStyleResolver.Match("Assets/场景-été/Child", "id"), Is.SameAs(folder));
                Assert.That(FolderStyleResolver.Match("Assets/场景-Été2", "id"), Is.SameAs(rules[first + 2]));
                Assert.That(FolderStyleResolver.Match("Assets/场景-Été23", "id"), Is.Null);
            }
            finally
            {
                rules.RemoveRange(first, 3);
                FolderStyleResolver.Invalidate();
            }
        }

        [Test]
        public void AssetMoveAndRenameKeepGuidRule()
        {
            var settings = FolderStyleSettings.instance;
            var guid = AssetDatabase.CreateFolder("Assets", "EP-" + Guid.NewGuid().ToString("N"));
            string source = AssetDatabase.GUIDToAssetPath(guid);
            var rule = new FolderRule("Unused", 20, 50, 80) { _byFolder = true, _guid = guid };
            settings._folders.Add(rule);
            try
            {
                FolderStyleResolver.Invalidate();
                Assert.That(FolderStyleResolver.GetEntry(guid).Rule, Is.SameAs(rule));
                rule._recursive = true;
                FolderStyleSettings.instance.Refresh();
                Assert.That(FolderStyleResolver.Match(source + "/Nested", "child"), Is.SameAs(rule));
                Assert.That(AssetDatabase.MoveAsset(source, source + "-Moved"), Is.Empty);
                FolderStyleResolver.Invalidate();
                Assert.That(AssetDatabase.GUIDToAssetPath(guid), Is.EqualTo(source + "-Moved"));
                Assert.That(FolderStyleResolver.GetEntry(guid).Rule, Is.SameAs(rule));
            }
            finally
            {
                settings._folders.Remove(rule);
                AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(guid));
                FolderStyleResolver.Invalidate();
            }
        }

        [TestCase(-8, 1)]
        [TestCase(0, 1)]
        [TestCase(5, 5)]
        [TestCase(99, 10)]
        public void IconLimitIsSafeForImportedSettings(int configured, int expected)
        {
            var settings = HierarchySettings.instance;
            settings._maxIcons = configured;
            var target = new GameObject("Many components");
            try
            {
                for (int i = 0; i < 12; i++) target.AddComponent<BoxCollider>();
                Assert.That(settings.IconLimit, Is.EqualTo(expected));
                Assert.That(HierarchyDrawer.GetRequestedSlotCount(target), Is.EqualTo(expected + 1));
                settings._activeToggle = false;
                Assert.That(HierarchyDrawer.GetRequestedSlotCount(target), Is.EqualTo(expected));
                settings._components = false;
                Assert.That(HierarchyDrawer.GetRequestedSlotCount(target), Is.Zero);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        [Test]
        public void RowCacheEvictsOldestAndUpdatesExistingKeysWithoutDuplicates()
        {
            var rows = new RowCache<string, int>(2);
            rows.Store("A", 1);
            rows.Store("A", 2);
            rows.Store("B", 3);
            Assert.That(rows.TryGetValue("A", out int value), Is.True);
            Assert.That(value, Is.EqualTo(2));
            rows.Store("C", 4);
            rows.Store("D", 5);
            Assert.That(rows.TryGetValue("A", out _), Is.False);
            Assert.That(rows.TryGetValue("B", out _), Is.False);
            Assert.That(rows.Count, Is.EqualTo(2));
            rows.Clear();
            rows.Store("A", 6);
            Assert.That(rows.Count, Is.EqualTo(1));
        }

        [Test]
        public void TreeOnlyEntryCanBeUpgradedForInspector()
        {
            string guid = AssetDatabase.AssetPathToGUID(EditorFolder);
            var depthOnly = FolderStyleResolver.GetEntry(guid, false);
            Assert.That(depthOnly.Depth, Is.EqualTo(2));
            Assert.That(depthOnly.StyleResolved, Is.False);
            Assert.That(depthOnly.Rule, Is.Null);
            var styled = FolderStyleResolver.GetEntry(guid);
            Assert.That(styled.Depth, Is.EqualTo(depthOnly.Depth));
            Assert.That(styled.Rule._name, Is.EqualTo("Editor"));
            Assert.That(FolderStyleResolver.GetEntry(guid, false).Rule, Is.SameAs(styled.Rule));
            Assert.That(FolderStyleResolver.CachedEntryCount, Is.EqualTo(1));
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void ProjectAndInspectorSubscribeIndependently(bool project, bool inspector)
        {
            for (int i = 0; i < 2; i++)
            {
                ProjectEnhancement.Configure(project);
                InspectorEnhancement.Configure(inspector);
            }

            int expected = (project ? 1 : 0) + (inspector ? 1 : 0);
            Assert.That(FolderStyleResolver.SubscriberCount, Is.EqualTo(expected));
            ProjectEnhancement.Configure(false);
            Assert.That(FolderStyleResolver.SubscriberCount, Is.EqualTo(inspector ? 1 : 0));
            InspectorEnhancement.Configure(false);
            Assert.That(FolderStyleResolver.SubscriberCount, Is.Zero);
        }

        [Test]
        public void BackgroundOnlyProjectNeedsNoFolderUpdates()
        {
            var project = Project.ProjectSettings.instance;
            project._folderColors = project._folderIcons = project._treeLines = false;
            project.Refresh();
            InspectorEnhancement.Configure(false);
            Assert.That(FolderStyleResolver.SubscriberCount, Is.Zero);
            project._treeLines = true;
            project.Refresh();
            Assert.That(FolderStyleResolver.SubscriberCount, Is.EqualTo(1));
        }
    }
}
