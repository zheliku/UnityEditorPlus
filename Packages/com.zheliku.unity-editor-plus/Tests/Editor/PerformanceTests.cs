using System;
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEditorPlus.Editor.FolderStyles;
using UnityEditorPlus.Editor.Hierarchy;
using UnityEditorPlus.Editor.Inspector;
using UnityEditorPlus.Editor.Project;
using Object = UnityEngine.Object;

namespace UnityEditorPlus.Editor.Tests
{
    public sealed class PerformanceTests : EditorTestFixture
    {
        [UnityTest]
        public IEnumerator FolderRulesRepaintCost()
        {
            var provider = new FolderStyleSettingsProvider();
            var window = ScriptableObject.CreateInstance<ProbeWindow>();
            var samples = new int[9];
            var recorder = UnityEngine.Profiling.Recorder.Get("GC.Alloc");
            recorder.enabled = false;
            recorder.FilterToCurrentThread();
            var elapsed = new double[samples.Length];
            var clock = new System.Diagnostics.Stopwatch();
            int draws = 0;
            provider.OnActivate("", null);
            try
            {
                window.position = new Rect(40, 40, 480, 810);
                window.Draw = () =>
                {
                    if (Event.current.type != EventType.Repaint || draws >= samples.Length)
                    {
                        provider.OnGUI("");
                        return;
                    }

                    recorder.enabled = true;
                    clock.Restart();
                    provider.OnGUI("");
                    clock.Stop();
                    recorder.enabled = false;
                    samples[draws] = recorder.sampleBlockCount;
                    elapsed[draws++] = clock.Elapsed.TotalMilliseconds;
                };
                window.ShowUtility();
                yield return null;
                for (int i = 0; i < samples.Length; i++)
                {
                    window.SendEvent(new Event { type = EventType.Layout });
                    window.SendEvent(new Event { type = EventType.Repaint });
                }
                Assert.That(window.Failure, Is.Null);
                Assert.That(draws, Is.EqualTo(samples.Length));
                Array.Sort(samples);
                Array.Sort(elapsed);
                Debug.Log($"EDITORPLUS_SETTINGS Repaint GC={samples[4]} MedianMs={elapsed[4]:F4}");
            }
            finally
            {
                recorder.enabled = false;
                recorder.CollectFromAllThreads();
                window.Close();
                provider.OnDeactivate();
            }
        }

        [TestCase(30)]
        [TestCase(530)]
        [TestCase(5000)]
        public void BuildIndexForDescendingNames(int count)
        {
            var rules = FolderStyleSettings.instance._folders;
            rules.Clear();
            for (int i = count; i > 0; i--)
            {
                rules.Add(new FolderRule($"Group{i:D5}", 8, 12, 36));
            }

            var timer = new System.Diagnostics.Stopwatch();
            var times = new double[7];
            for (int pass = 0; pass < times.Length; pass++)
            {
                FolderStyleResolver.Invalidate();
                timer.Restart();
                var match = FolderStyleResolver.Match("Assets/Group00001", "id");
                timer.Stop();
                times[pass] = timer.Elapsed.TotalMilliseconds;
                Assert.That(match, Is.SameAs(rules[count - 1]));
            }
            Array.Sort(times);
            Debug.Log($"EDITORPLUS_INDEX Descending={count} MedianMs={times[3]:F4}");
        }

        [TestCase(0)]
        [TestCase(500)]
        public void MatchFoldersAcrossLargeProjects(int extraRules)
        {
            var rules = FolderStyleSettings.instance._folders;
            const string path = "Assets/Levels/Harbor/Buildings/Unstyled";
            for (int i = 0; i < extraRules; i++)
            {
                rules.Add(new FolderRule("Depot" + i, 8, 12, 36));
            }
            FolderStyleResolver.Invalidate();
            const int iterations = 1000;
            FolderRule match = null;
            for (int i = 0; i < 20; i++)
            {
                match = FolderStyleResolver.Match(path, "absent");
            }
            var timer = new System.Diagnostics.Stopwatch();
            var times = new double[7];

            for (int pass = 0; pass < times.Length; pass++)
            {
                timer.Restart();
                for (int i = 0; i < iterations; i++)
                {
                    match = FolderStyleResolver.Match(path, "absent");
                }
                timer.Stop();
                times[pass] = timer.Elapsed.TotalMilliseconds;
            }
            int allocations = CountAllocations(() => FolderStyleResolver.Match(path, "absent"), iterations);
            Array.Sort(times);
            Assert.That(match, Is.Null);
            Debug.Log($"EDITORPLUS_RULES Rules={rules.Count} N={iterations} " +
                      $"MedianMs={times[3]:F4} GC={allocations}");
            Assert.That(allocations, Is.Zero);
        }

        [Test]
        public void NameHitAndAncestorLookupReuseTheIndex()
        {
            var rules = FolderStyleSettings.instance._folders;
            rules[0]._recursive = true;
            FolderStyleResolver.Invalidate();
            const string direct = "Assets/Gameplay/Scripts";
            const string nested = direct + "/Combat/Enemies";
            Assert.That(FolderStyleResolver.Match(direct, "id"), Is.SameAs(rules[0]));
            Assert.That(FolderStyleResolver.Match(nested, "nested"), Is.SameAs(rules[0]));
            Assert.That(CountAllocations(() => FolderStyleResolver.Match(direct, "id"), 1000), Is.Zero);
            Assert.That(CountAllocations(() => FolderStyleResolver.Match(nested, "nested"), 1000), Is.Zero);
        }

        [Test]
        public void ShortcutMatchingAvoidsAllocations()
        {
            var keys = HierarchySettings.instance._shortcuts;
            var input = new Event { type = EventType.KeyDown, keyCode = KeyCode.E };
            const int iterations = 10000;
            var times = new double[7];
            var timer = new System.Diagnostics.Stopwatch();
            foreach (var modifiers in new[] { EventModifiers.None, ActionKey, EventModifiers.Alt })
            {
                input.modifiers = modifiers;
                bool matched = keys.TryGetCommand(input, out _);
                Assert.That(matched, Is.EqualTo(modifiers != EventModifiers.Alt));
                for (int pass = 0; pass < times.Length; pass++)
                {
                    timer.Restart();
                    for (int i = 0; i < iterations; i++) keys.TryGetCommand(input, out _);
                    timer.Stop();
                    times[pass] = timer.Elapsed.TotalMilliseconds;
                }
                Array.Sort(times);
                int allocations = CountAllocations(() => keys.TryGetCommand(input, out _), iterations);
                Debug.Log($"EDITORPLUS_KEYS {modifiers} N={iterations} MedianMs={times[3]:F4} GC={allocations}");
                Assert.That(allocations, Is.Zero);
            }
        }

        [UnityTest]
        public IEnumerator VisibleRowsReuseLookups()
        {
            string guid = AssetDatabase.AssetPathToGUID(EditorFolder);
            var root = BuildHierarchy();
            var folderEditor = UnityEditor.Editor.CreateEditor(AssetDatabase.LoadMainAssetAtPath(EditorFolder));
            var window = ScriptableObject.CreateInstance<ProbeWindow>();
            bool measured = false;
            try
            {
                window.position = new Rect(40, 40, 480, 300);
                window.Draw = () =>
                {
                    if (Event.current.type != EventType.Repaint || measured) return;
                    measured = true;
                    var row = new Rect(48, 10, 340, 16);
                    MeasureDrawing("Project", () => ProjectEnhancement.DrawProjectItem(guid, row));
                    MeasureDrawing("Hierarchy", () => HierarchyDrawer.DrawControls(root, row));
                    var leaf = root.transform.Find("Pilot/Camera");
                    var guides = TreeGuideLayout.FromToolkitRow(120f, 42f, 3, EditorGUIUtility.pixelsPerPoint);
                    MeasureDrawing("TreeLines", () => HierarchyDrawer.DrawTree(row, leaf, guides));
                    var cargo = root.transform.Find("Cargo").gameObject;
                    cargo.name = "Gantry Crane · Oversized Load Control Station · North Terminal Dock 03";
#if UNITY_6000_4_OR_NEWER
                    var id = cargo.GetEntityId();
#else
                    var id = cargo.GetInstanceID();
#endif
                    MeasureDrawing("LongName", () => ClassicHierarchyAdapter.OnHierarchyItemGUI(id, row));
                    var narrow = new Rect(48, 10, 36, 16);
                    MeasureDrawing("Overflow", () => HierarchyDrawer.DrawControls(cargo, narrow));
                    MeasureDrawing("Inspector", () => InspectorEnhancement.DrawFolderHeader(folderEditor));
                };
                window.ShowUtility();
                yield return null;
                window.SendEvent(new Event { type = EventType.Repaint });
                Assert.That(window.Failure, Is.Null);
                Assert.That(measured, Is.True);
                Assert.That(FolderStyleResolver.TryGetCachedEntry(guid, out _), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(folderEditor);
                window.Close();
                Object.DestroyImmediate(root);
            }
        }

        private static void MeasureDrawing(string name, TestDelegate draw)
        {
            for (int i = 0; i < 16; i++) draw();
            var samples = new double[7];
            var clock = new System.Diagnostics.Stopwatch();
            for (int pass = 0; pass < samples.Length; pass++)
            {
                clock.Restart();
                for (int i = 0; i < 100; i++) draw();
                clock.Stop();
                samples[pass] = clock.Elapsed.TotalMilliseconds;
            }
            Array.Sort(samples);
            int allocations = CountAllocations(draw, 100);
            Debug.Log($"EDITORPLUS_PERF {name} N=100 MedianMs={samples[3]:F4} GC={allocations}");
            Assert.That(allocations, Is.Zero);
        }

        private static int CountAllocations(TestDelegate action, int count)
        {
            Assert.That(() => GC.KeepAlive(new byte[64]), UnityEngine.TestTools.Constraints.Is.AllocatingGCMemory());
            action();
            var recorder = UnityEngine.Profiling.Recorder.Get("GC.Alloc");
            recorder.enabled = false;
            recorder.FilterToCurrentThread();
            recorder.enabled = true;
            try
            {
                for (int i = 0; i < count; i++) action();
            }
            finally
            {
                recorder.enabled = false;
                recorder.CollectFromAllThreads();
            }
            return recorder.sampleBlockCount;
        }
    }
}
