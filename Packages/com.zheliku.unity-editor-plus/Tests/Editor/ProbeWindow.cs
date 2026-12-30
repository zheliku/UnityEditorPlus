using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace UnityEditorPlus.Editor.Tests
{
    internal sealed class ProbeWindow : EditorWindow
    {
        internal Action Draw;
        internal Exception Failure;

        private void OnGUI()
        {
            try
            {
                Draw?.Invoke();
            }
            catch (Exception exception) when (!(exception is ExitGUIException))
            {
                Failure = exception;
            }
        }

        internal static void CaptureWindow(EditorWindow window, string directory, string name)
        {
            var image = ReadWindowPixels(window);
            try
            {
                File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
            }
            finally
            {
                DestroyImmediate(image);
            }
        }

        internal static Texture2D ReadWindowPixels(EditorWindow window)
        {
            const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static |
                                       BindingFlags.Instance;
            Assembly editor = typeof(EditorWindow).Assembly;
            object view = typeof(EditorWindow).GetField("m_Parent", Flags).GetValue(window);
            int pixelWidth = Mathf.RoundToInt(window.position.width * EditorGUIUtility.pixelsPerPoint);
            int pixelHeight = Mathf.RoundToInt(window.position.height * EditorGUIUtility.pixelsPerPoint);
            var render = RenderTexture.GetTemporary(pixelWidth, pixelHeight, 0);
            RenderTexture previous = RenderTexture.active;
            var image = new Texture2D(render.width, render.height, TextureFormat.RGB24, false);
            try
            {
                editor.GetType("UnityEditor.GUIView", true).GetMethod("RepaintImmediately", Flags).Invoke(view, null);
                editor.GetType("UnityEditor.GUIView", true).GetMethod("GrabPixels", Flags).Invoke(
                    view,
                    new object[] { render, new Rect(0, 0, pixelWidth, pixelHeight) }
                );
                RenderTexture.active = render;
                image.ReadPixels(new Rect(0, 0, render.width, render.height), 0, 0);
                if (SystemInfo.graphicsUVStartsAtTop)
                {
                    Color32[] pixels = image.GetPixels32();
                    for (int y = 0; y < pixelHeight / 2; y++)
                    {
                        for (int x = 0; x < pixelWidth; x++)
                        {
                            int first = y * pixelWidth + x;
                            int last = (pixelHeight - y - 1) * pixelWidth + x;
                            (pixels[first], pixels[last]) = (pixels[last], pixels[first]);
                        }
                    }

                    image.SetPixels32(pixels);
                }

                image.Apply();
                return image;
            }
            catch
            {
                DestroyImmediate(image);
                throw;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(render);
            }
        }

        internal sealed class DrawRecord
        {
            internal string Text;
            internal string Style;
            internal Rect Rect;
            internal float TextInset;
            internal float Left => Rect.x + TextInset;
        }

        private void DrawNow()
        {
            SendEvent(new Event { type = EventType.Layout });
            SendEvent(new Event { type = EventType.Repaint });
        }

        internal void Click(string text)
        {
            Click(RecordDraws().First(record => record.Text == text).Rect.center);
        }

        internal void TypeCharacter(char character)
        {
            SendEvent(new Event { type = EventType.KeyDown, character = character });
            SendEvent(new Event { type = EventType.KeyUp, character = character });
            DrawNow();
        }

        internal void ScrollDown()
        {
            SendEvent(new Event
            {
                type = EventType.ScrollWheel,
                mousePosition = position.size * 0.5f,
                delta = new Vector2(0, 6)
            });
        }

        internal void ClickToggle(string label)
        {
            var rows = RecordDraws();
            var y = rows.First(row => row.Text == label).Rect.center.y;
            var toggle = rows.First(row => string.Equals(row.Style, "toggle", StringComparison.OrdinalIgnoreCase)
                && Mathf.Abs(row.Rect.center.y - y) < 2f);
            Click(toggle.Rect.center);
        }

        private void Click(Vector2 point)
        {
            SendEvent(new Event { type = EventType.MouseDown, mousePosition = point, button = 0, clickCount = 1 });
            SendEvent(new Event { type = EventType.MouseUp, mousePosition = point, button = 0, clickCount = 1 });
            DrawNow();
        }

        internal List<DrawRecord> RecordDraws()
        {
            const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static |
                                       BindingFlags.Instance;
            Assembly editor = typeof(EditorWindow).Assembly;
            object view = typeof(EditorWindow).GetField("m_Parent", Flags).GetValue(this);
            Type debugger = editor.GetType("UnityEditor.GUIViewDebuggerHelper", true);
            Type instruction = editor.GetType("UnityEditor.IMGUIDrawInstruction", true);
            var instructions = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(instruction));
            debugger.GetMethod("DebugWindow", Flags).Invoke(null, new[] { view });
            try
            {
                DrawNow();
                MethodInfo getDraws = debugger.GetMethod("GetDrawInstructions", Flags);
                object[] arguments = getDraws.GetParameters().Length == 1
                    ? new object[] { instructions }
                    : new object[] { instructions, false };
                getDraws.Invoke(null, arguments);
                var records = new List<DrawRecord>();
                foreach (object item in instructions)
                {
                    var content = (GUIContent)instruction.GetField("usedGUIContent", Flags).GetValue(item);
                    var style = (GUIStyle)instruction.GetField("usedGUIStyle", Flags).GetValue(item);
                    records.Add(
                        new DrawRecord
                        {
                            Text = content?.text ?? string.Empty,
                            Style = style?.name,
                            Rect = (Rect)instruction.GetField("rect", Flags).GetValue(item),
                            TextInset = style == null ? 0 : style.padding.left + style.contentOffset.x
                        }
                    );
                }

                return records;
            }
            finally
            {
                debugger.GetMethod("StopDebugging", Flags).Invoke(null, null);
            }
        }
    }
}
