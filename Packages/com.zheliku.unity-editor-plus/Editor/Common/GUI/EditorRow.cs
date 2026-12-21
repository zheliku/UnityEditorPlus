using UnityEditor;
using UnityEngine;

namespace UnityEditorPlus.Editor
{
    /// <summary>
    /// 为层级和项目列表绘制同一套底色、分隔线和树线。
    /// </summary>
    internal static class EditorRow
    {
        /// <summary>
        /// 按可见行的位置绘制背景，不覆盖原生选中状态。
        /// </summary>
        /// <param name="row">行范围。</param>
        /// <param name="y">列表中的纵坐标。</param>
        /// <param name="alternate">是否显示隔行底色。</param>
        /// <param name="separators">是否绘制行间分隔线。</param>
        internal static void DrawBackground(Rect row, float y, bool alternate, bool separators)
        {
            var settings = GeneralSettings.instance;
            if (alternate && (Mathf.RoundToInt(y / row.height) & 1) != 0)
            {
                EditorGUI.DrawRect(row, settings._rowColor);
            }

            if (separators)
            {
                row.yMin = row.yMax - 1f / EditorGUIUtility.pixelsPerPoint;
                EditorGUI.DrawRect(row, settings._separatorColor);
            }
        }

        /// <summary>
        /// 在折叠箭头左边画出到父节点的连接线。
        /// </summary>
        /// <param name="row">这一行的高度和起点。</param>
        /// <param name="x">父级竖线的位置。</param>
        /// <param name="indent">每层缩进。</param>
        /// <param name="last">是否在当前行结束竖线。</param>
        internal static void DrawBranch(Rect row, float x, float indent, bool last)
        {
            Color color = GeneralSettings.instance._lineColor;
            float stroke = 1f / EditorGUIUtility.pixelsPerPoint;
            EditorGUI.DrawRect(new Rect(x, row.y, stroke, last ? row.height * 0.5f : row.height), color);
            EditorGUI.DrawRect(new Rect(x, row.center.y, indent - 6f, stroke), color);
        }
    }
}
