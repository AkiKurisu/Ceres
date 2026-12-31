using System;
using UnityEngine;
using UnityEngine.UIElements;
using PointerType = UnityEngine.UIElements.PointerType;

namespace Ceres.UIElements
{
    /// <summary>
    /// Shows <see cref="VisualElement.tooltip"/> in runtime panels, which Unity only displays in the Editor.
    /// </summary>
    public sealed class UIToolkitTooltip : IDisposable
    {
        private const long DelayMs = 450;
        private const float Offset = 16f;
        private const float Margin = 4f;

        private readonly VisualElement _host;
        private readonly Label _label;
        private readonly IVisualElementScheduledItem _delay;
        private VisualElement _source;
        private Vector2 _pointer;
        private bool _explicit;

        public UIToolkitTooltip(VisualElement host)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _label = new Label { pickingMode = PickingMode.Ignore };
            _label.AddToClassList("ceres-tooltip");
            _label.style.display = DisplayStyle.None;
            _label.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            _host.Add(_label);
            _delay = _host.schedule.Execute(ShowSource);
            _delay.Pause();
            _host.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            _host.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            _host.RegisterCallback<PointerLeaveEvent>(OnPointerLeave);
        }

        /// <summary>Area the tooltip must stay inside, in host coordinates. The whole host when null.</summary>
        public Rect? Bounds { get; set; }

        /// <summary>Shows text for content that is drawn rather than built from elements, until <see cref="Hide"/>.</summary>
        public void Show(string text, Vector2 worldPosition)
        {
            _explicit = true;
            _pointer = worldPosition;
            Display(text);
        }

        public void Hide()
        {
            _explicit = false;
            _source = null;
            _delay.Pause();
            _label.style.display = DisplayStyle.None;
        }

        public void Dispose()
        {
            Hide();
            _host.UnregisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            _host.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            _host.UnregisterCallback<PointerLeaveEvent>(OnPointerLeave);
            _label.RemoveFromHierarchy();
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (evt.pointerType != PointerType.mouse || evt.pressedButtons != 0) return;
            _pointer = evt.position;
            VisualElement source = FindSource(evt.target as VisualElement);
            if (source == _source) return;
            if (_explicit && source == null) return;
            Hide();
            _source = source;
            if (source != null) _delay.ExecuteLater(DelayMs);
        }

        private void OnPointerDown(PointerDownEvent evt) => Hide();

        private void OnPointerLeave(PointerLeaveEvent evt) => Hide();

        private VisualElement FindSource(VisualElement element)
        {
            for (; element != null && element != _host; element = element.parent)
            {
                if (!string.IsNullOrEmpty(element.tooltip)) return element;
            }
            return null;
        }

        private void ShowSource()
        {
            if (_source?.panel != null) Display(_source.tooltip);
        }

        private void Display(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            _label.text = text;
            _label.style.display = DisplayStyle.Flex;
            _label.BringToFront();
            Place();
        }

        private void OnGeometryChanged(GeometryChangedEvent evt) => Place();

        private void Place()
        {
            Rect area = Bounds ?? _host.contentRect;
            Vector2 pointer = _host.WorldToLocal(_pointer);
            Vector2 size = _label.layout.size;
            if (float.IsNaN(size.x) || float.IsNaN(size.y)) return;
            float y = pointer.y + Offset;
            if (y + size.y > area.yMax - Margin) y = pointer.y - size.y - Margin;
            _label.style.left = Mathf.Clamp(pointer.x, area.xMin + Margin, Mathf.Max(area.xMin + Margin, area.xMax - Margin - size.x));
            _label.style.top = Mathf.Max(area.yMin + Margin, y);
        }
    }
}
