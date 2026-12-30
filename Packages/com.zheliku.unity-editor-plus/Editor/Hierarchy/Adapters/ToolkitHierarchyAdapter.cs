#if UNITY_6000_5_OR_NEWER
using System.Runtime.CompilerServices;
using Unity.Hierarchy;
using Unity.Hierarchy.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityEditorPlus.Editor.Hierarchy
{
#if UNITY_6000_7_OR_NEWER
    // 窗口和订阅跨 Play Mode 存活，关闭增强时由模块释放。
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class ToolkitHierarchyAdapter
    {
        private static readonly ConditionalWeakTable<HierarchyViewItem, ToolkitRow> s_rows = new();

        private static bool s_subscribed;

        /// <summary>
        /// 新窗口使用虚拟列表，打开设置时也要更新已经绑定的行。
        /// </summary>
        /// <param name="enabled">是否显示增强控件。</param>
        internal static void Configure(bool enabled)
        {
            if (enabled != s_subscribed)
            {
                s_subscribed = enabled;
                if (enabled)
                {
                    HierarchyWindow.BindViewItem += OnBindViewItem;
                    HierarchyWindow.UnbindViewItem += OnUnbindViewItem;
                }
                else
                {
                    HierarchyWindow.BindViewItem -= OnBindViewItem;
                    HierarchyWindow.UnbindViewItem -= OnUnbindViewItem;
                }
            }
            else if (!enabled) return;

            foreach (var window in Resources.FindObjectsOfTypeAll<HierarchyWindow>())
            {
                window.rootVisualElement.Query<HierarchyViewItem>().ForEach(item =>
                {
                    if (enabled) OnBindViewItem(window, window.View, item);
                    else OnUnbindViewItem(window, window.View, item);
                });
            }
        }

        internal static bool Execute(EditorWindow editor, Vector2? pointer, TreeCommand command)
        {
            if (editor is not HierarchyWindow window) return false;
            var view = window.View;
            if (view == null || view.Filtering) return false;
            var model = view.ViewModel;
            var item = pointer.HasValue ? PickRow(window, pointer.Value) : null;
            HierarchyNode node;
            if (item != null && model.GetChildrenCount(item.Node) > 0)
            {
                node = item.Node;
            }
            else
            {
                System.Span<HierarchyNode> selected = stackalloc HierarchyNode[1];
                if (model.GetNodesWithFlags(HierarchyNodeFlags.Selected, selected) == 0) return false;
                node = selected[0];
                if (model.GetChildrenCount(node) == 0) return false;
            }
            bool expand = !view.IsExpanded(node);
            if (command == TreeCommand.ToggleBranch)
            {
                if (expand) view.ExpandRecursive(node, HierarchyTraversalDirection.Children);
                else view.CollapseRecursive(node, HierarchyTraversalDirection.Children);
            }
            else if (expand) view.Expand(node);
            else view.Collapse(node);
            return true;
        }

        private static HierarchyViewItem PickRow(HierarchyWindow window, Vector2 pointer)
        {
            var root = window.rootVisualElement;
            Vector2 point = root.LocalToWorld(pointer);
            // 先命中指针所在的元素，再沿父链找到该行，避免每次按键枚举整个窗口。
            var hit = root.panel?.Pick(point);
            if (hit == null) return null;
            var item = hit as HierarchyViewItem ?? hit.GetFirstAncestorOfType<HierarchyViewItem>();
            if (item != null) return item;
            // 名称列以外的空白区域和可见性开关同属该行。
            var row = hit;
            while (row != null && !row.ClassListContains(BaseVerticalCollectionView.itemUssClassName))
                row = row.parent;
            return row?.Q<HierarchyViewItem>();
        }

        /// <summary>
        /// 从窗口提供的节点处理器识别物体，跳过场景标题等其他行。
        /// </summary>
        /// <param name="window">层级窗口。</param>
        /// <param name="view">当前视图。</param>
        /// <param name="item">复用的列表行。</param>
        private static void OnBindViewItem(HierarchyWindow window, HierarchyView view, HierarchyViewItem item)
        {
            if (item.Handler is HierarchyGameObjectHandler handler)
            {
                GameObject target = handler.GetGameObject(item.Node);
                if (target != null)
                {
                    s_rows.GetValue(item, static key => new ToolkitRow(key)).AttachToRow(target);
                    return;
                }
            }
            OnUnbindViewItem(window, view, item);
        }

        /// <summary>
        /// 行移出可见范围时放开物体，保留可复用的控件。
        /// </summary>
        /// <param name="window">层级窗口。</param>
        /// <param name="view">当前视图。</param>
        /// <param name="item">即将回收的行。</param>
        private static void OnUnbindViewItem(HierarchyWindow window, HierarchyView view, HierarchyViewItem item)
        {
            if (s_rows.TryGetValue(item, out ToolkitRow row))
            {
                row.DetachFromRow();
            }
        }

        /// <summary>
        /// 一行只创建一次控件。背景不接收点击，交互区域由原生右侧容器排版。
        /// </summary>
        private sealed class ToolkitRow
        {
            private readonly HierarchyViewItem _viewItem;
            private readonly IMGUIContainer _backgroundLayer;
            private readonly IMGUIContainer _componentControls;
            private readonly EventCallback<GeometryChangedEvent> _onGeometryChanged;
            private GameObject _target;
            private int _requestedSlotCount;
            private int _visibleSlotCount = -1;
            private float _nameWidth;
            private int _visibleDepth;
            private bool _iconsHidden;
            private StyleEnum<Overflow> _originalOverflow;
            private StyleEnum<TextOverflow> _originalTextOverflow;
            private StyleEnum<DisplayStyle> _originalIconDisplay;
            private StyleEnum<DisplayStyle> _originalOverlayDisplay;

            /// <summary>
            /// 创建不影响原生选择、拖拽和折叠的行装饰。
            /// </summary>
            /// <param name="item">宿主行。</param>
            internal ToolkitRow(HierarchyViewItem item)
            {
                _viewItem = item;
                _onGeometryChanged = OnGeometryChanged;
                _backgroundLayer = new IMGUIContainer(DrawBackground)
                {
                    name = "editorplus-hierarchy-lines",
                    pickingMode = PickingMode.Ignore,
                    focusable = false,
                    style = { position = Position.Absolute, left = 0, top = 0, right = 0, bottom = 0 }
                };
                _componentControls = new IMGUIContainer(DrawRowControls)
                {
                    name = "editorplus-hierarchy-components",
                    focusable = false,
                    style = { height = 16f, marginLeft = 4f }
                };
            }

            /// <summary>
            /// 将本行绑定到当前物体。
            /// </summary>
            /// <param name="target">当前物体。</param>
            internal void AttachToRow(GameObject target)
            {
                _target = target;
                var settings = HierarchySettings.instance;
                SetLeadingIconsHidden(settings._hideLeadingIcons);
                if (settings.HasToolkitBackground)
                {
                    _visibleDepth = settings._treeLines ? GetVisibleDepth() : 0;
                    // Unity 会将同一个名称单元格复用到另一行，旧行可能仍持有背景层。
                    var container = _viewItem.RowContainer;
                    if (_backgroundLayer.parent != container) container.Add(_backgroundLayer);
                    _backgroundLayer.MarkDirtyRepaint();
                }
                else
                {
                    _backgroundLayer.RemoveFromHierarchy();
                }

                _requestedSlotCount = HierarchyDrawer.GetRequestedSlotCount(target);
                if (_requestedSlotCount == 0)
                {
                    RemoveControls();
                    return;
                }

                if (_componentControls.parent == null)
                {
                    _originalOverflow = _viewItem.Name.style.overflow;
                    _originalTextOverflow = _viewItem.Name.style.textOverflow;
                    _viewItem.Name.style.overflow = Overflow.Hidden;
                    _viewItem.Name.style.textOverflow = TextOverflow.Ellipsis;
                    _viewItem.RightCustomContainer.Add(_componentControls);
                    _viewItem.RegisterCallback(_onGeometryChanged);
                    _viewItem.Name.RegisterCallback(_onGeometryChanged);
                }
                _nameWidth = 0;
                UpdateControlsWidth();
                _componentControls.MarkDirtyRepaint();
            }

            // 原生图标和叠加标记是相邻元素。隐藏时释放占位，行复用时还原原有内联样式。
            private void SetLeadingIconsHidden(bool hidden)
            {
                if (_iconsHidden == hidden) return;
                _iconsHidden = hidden;
                var icon = _viewItem.Icon.style;
                var overlay = _viewItem.OverlayIcon.style;
                if (hidden)
                {
                    _originalIconDisplay = icon.display;
                    _originalOverlayDisplay = overlay.display;
                    icon.display = DisplayStyle.None;
                    overlay.display = DisplayStyle.None;
                }
                else
                {
                    icon.display = _originalIconDisplay;
                    overlay.display = _originalOverlayDisplay;
                }
            }

            private void OnGeometryChanged(GeometryChangedEvent _) => UpdateControlsWidth();

            private void UpdateControlsWidth()
            {
                // 其他原生列会挤压 Name。以本列的右边界计算，不能拿整个窗口宽度分配图标。
                float available = _viewItem.worldBound.xMax - _viewItem.Name.worldBound.x;
                int slots = _requestedSlotCount;
                if (available > 0 && _viewItem.Name.panel != null)
                {
                    if (_nameWidth <= 0 && !string.IsNullOrEmpty(_viewItem.Name.text))
                    {
                        _nameWidth = _viewItem.Name.MeasureTextSize(_viewItem.Name.text,
                            0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
                    }

                    slots = HierarchyDrawer.CalculateVisibleSlotCount(_requestedSlotCount, available, _nameWidth);
                }

                if (slots == _visibleSlotCount) return;
                _visibleSlotCount = slots;
                // 留一个物理像素，避免 150% 缩放时最后一个图标因取整消失。
                _componentControls.style.width = slots > 0
                    ? slots * HierarchyDrawer.SlotWidth + 1f / EditorGUIUtility.pixelsPerPoint
                    : 0f;
            }

            /// <summary>
            /// 去掉本行自己的控件，不清空其他扩展的内容。
            /// </summary>
            internal void DetachFromRow()
            {
                _target = null;
                SetLeadingIconsHidden(false);
                _backgroundLayer.RemoveFromHierarchy();
                RemoveControls();
            }

            private void RemoveControls()
            {
                if (_componentControls.parent == null) return;
                _viewItem.Name.style.overflow = _originalOverflow;
                _viewItem.Name.style.textOverflow = _originalTextOverflow;
                _viewItem.UnregisterCallback(_onGeometryChanged);
                _viewItem.Name.UnregisterCallback(_onGeometryChanged);
                _componentControls.RemoveFromHierarchy();
            }

            // 聚焦子树时，当前根的直接子项从第零层开始。虚拟行重绑时重新取深度。
            private int GetVisibleDepth()
            {
                var view = _viewItem.View;
                var model = view.ViewModel;
                var root = model.GetRoot();
                int depth = model.GetDepth(_viewItem.Node);
                return root == view.Source.Root ? depth : depth - model.GetDepth(root) - 1;
            }

            /// <summary>
            /// 根据当前行的实际缩进与位置画线。
            /// </summary>
            private void DrawBackground()
            {
                if (_target == null || Event.current.type != EventType.Repaint || _backgroundLayer.layout.height <= 0)
                {
                    return;
                }

                Rect row = _backgroundLayer.contentRect;
                var settings = HierarchySettings.instance;
                // 沿用 Unity 的奇偶行标记，避免给原生浅色行补色而抹平斑马纹。
                var container = _viewItem.RowContainer;
                if (settings._tintToolkitRows && !_viewItem.View.IsSelected(_viewItem.Node) &&
                    container.ClassListContains(BaseVerticalCollectionView.itemAlternativeBackgroundUssClassName))
                {
                    EditorGUI.DrawRect(row, GeneralSettings.instance._rowColor);
                }
                if (settings._separators) EditorRow.DrawBackground(row, 0, false, true);
                if (settings._treeLines && _visibleDepth > 0 && !_viewItem.View.Filtering)
                {
                    var toggle = _viewItem.Toggle;
                    float arrowX = _backgroundLayer.WorldToLocal(toggle.worldBound.center).x;
                    float offset = toggle.parent.resolvedStyle.translate.x;
                    var layout = TreeGuideLayout.FromToolkitRow(arrowX, offset, _visibleDepth,
                        EditorGUIUtility.pixelsPerPoint);
                    HierarchyDrawer.DrawTree(row, _target.transform, layout);
                }
            }

            /// <summary>
            /// 复用传统窗口中的组件操作。
            /// </summary>
            private void DrawRowControls()
            {
                if (_target != null && (Event.current.type == EventType.Repaint || Event.current.isMouse))
                {
                    HierarchyDrawer.DrawControls(_target, _componentControls.contentRect);
                }
            }
        }
    }
}
#endif
