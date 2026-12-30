using UnityEngine;

namespace UnityEditorPlus.Editor
{
    /// <summary>当前行折叠箭头的位置与每层间距。新版树对相对于根的总缩进做像素对齐。</summary>
    internal readonly struct TreeGuideLayout
    {
        // 传统 Hierarchy 和 Project 都从图标左缘开始提供行矩形。
        internal const float ClassicIndent = 14f;
        private const float ClassicFoldoutOffset = 8f;
        private readonly float _originX;
        private readonly float _scale;
        private readonly int? _depth;
        internal readonly float Indent;

        private TreeGuideLayout(float originX, float indent, float scale, int? depth)
        {
            _originX = originX;
            Indent = indent;
            _scale = scale;
            _depth = depth;
        }

        internal static TreeGuideLayout FromClassicRow(float iconX, float scale) =>
            new(iconX - ClassicFoldoutOffset, ClassicIndent, scale, null);

        internal static TreeGuideLayout FromToolkitRow(float arrowX, float offset, int depth, float scale)
        {
            // 从 Unity 已对齐的总缩进还原步长。单像素竖线从箭头中心左侧的像素开始。
            float indent = depth > 0 ? Mathf.Round(offset / depth) : 0;
            float originX = AlignOffset(arrowX - offset, scale) - 1f / scale;
            return new TreeGuideLayout(originX, indent, scale, depth);
        }

        internal int MaxDistance => _depth ?? int.MaxValue;

        internal float GetAncestorX(int distance)
        {
            if (_depth.HasValue)
                return _originX + AlignOffset((_depth.Value - distance) * Indent, _scale);

            return Mathf.Floor((_originX - distance * Indent) * _scale) / _scale;
        }

        // 对齐整段缩进，避免小数缩放下逐层取整的误差累积。
        private static float AlignOffset(float value, float scale)
        {
            const float pixelTolerance = 0.02f;
            return Mathf.Ceil(value * scale - pixelTolerance) / scale;
        }
    }
}
