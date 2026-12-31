using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using PointerType = UnityEngine.UIElements.PointerType;

namespace Ceres.UIElements
{
    public sealed class UIToolkitMenuItem
    {
        public UIToolkitMenuItem(string text, Action action, bool keepOpen = false, bool destructive = false)
        {
            Text = text;
            Action = action;
            KeepOpen = keepOpen;
            Destructive = destructive;
        }

        public UIToolkitMenuItem(string text, IReadOnlyList<UIToolkitMenuItem> children)
        {
            Text = text;
            Children = children;
        }

        public string Text { get; }
        public Action Action { get; }
        public IReadOnlyList<UIToolkitMenuItem> Children { get; }
        public bool KeepOpen { get; }
        public bool Destructive { get; }
    }

    /// <summary>
    /// Pointer-anchored command menu. While open it covers its host, so an outside press only closes it.
    /// </summary>
    public sealed class UIToolkitMenu : VisualElement
    {
        private const float Margin = 4f;

        private readonly VisualElement _host;
        private readonly List<ScrollView> _panels = new();

        public UIToolkitMenu(VisualElement host)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            AddToClassList("ceres-overlay");
            focusable = true;
            RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.target == this) Close();
                evt.StopPropagation();
            });
            RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Escape) return;
                Close();
                evt.StopPropagation();
            });
        }

        public bool IsOpen => parent != null;

        /// <summary>Area the menu must stay inside, in host coordinates. The whole host when null.</summary>
        public Rect? Bounds { get; set; }

        /// <param name="worldPosition">Anchor in panel coordinates, such as a pointer event position.</param>
        public void Open(Vector2 worldPosition, IReadOnlyList<UIToolkitMenuItem> items)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));
            Close();
            if (items.Count == 0) return;
            _host.Add(this);
            Vector2 anchor = _host.WorldToLocal(worldPosition);
            AddPanel(items, new Rect(anchor, Vector2.zero), 0);
            Focus();
        }

        public void Close()
        {
            ClosePanels(0);
            RemoveFromHierarchy();
        }

        private void AddPanel(IReadOnlyList<UIToolkitMenuItem> items, Rect anchor, int level)
        {
            ClosePanels(level);
            var panel = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            panel.AddToClassList("ceres-menu");
            panel.style.visibility = Visibility.Hidden;
            panel.style.maxHeight = Area.height - Margin * 2f;
            foreach (UIToolkitMenuItem item in items) panel.Add(CreateRow(item, level));
            panel.RegisterCallback<GeometryChangedEvent>(_ => Place(panel, anchor));
            _panels.Add(panel);
            Add(panel);
        }

        private Button CreateRow(UIToolkitMenuItem item, int level)
        {
            var row = new Button { text = item.Text, tooltip = item.Text };
            row.AddToClassList("ceres-menu__item");
            if (item.Destructive) row.AddToClassList("ceres-menu__item--danger");
            if (item.Children == null)
            {
                row.clicked += () =>
                {
                    // Closed first so that an action can open another menu or a dialog.
                    if (!item.KeepOpen) Close();
                    item.Action?.Invoke();
                };
                row.RegisterCallback<PointerEnterEvent>(_ => ClosePanels(level + 1));
                return row;
            }

            row.AddToClassList("ceres-menu__item--parent");
            var arrow = new VisualElement { pickingMode = PickingMode.Ignore };
            arrow.AddToClassList("ceres-menu__arrow");
            row.Add(arrow);
            void OpenChildren() => AddPanel(item.Children, this.WorldToLocal(row.worldBound), level + 1);
            row.clicked += OpenChildren;
            row.RegisterCallback<PointerEnterEvent>(evt =>
            {
                if (evt.pointerType == PointerType.mouse) OpenChildren();
            });
            return row;
        }

        private Rect Area => Bounds ?? _host.contentRect;

        private void Place(VisualElement panel, Rect anchor)
        {
            Rect area = Area;
            Vector2 size = panel.layout.size;
            float x = anchor.xMax;
            if (x + size.x > area.xMax - Margin) x = anchor.xMin - size.x;
            panel.style.left = Mathf.Clamp(x, area.xMin + Margin, Mathf.Max(area.xMin + Margin, area.xMax - Margin - size.x));
            panel.style.top = Mathf.Clamp(anchor.yMin, area.yMin + Margin, Mathf.Max(area.yMin + Margin, area.yMax - Margin - size.y));
            panel.style.visibility = Visibility.Visible;
        }

        private void ClosePanels(int level)
        {
            for (int i = _panels.Count - 1; i >= level; i--)
            {
                _panels[i].RemoveFromHierarchy();
                _panels.RemoveAt(i);
            }
        }
    }
}
