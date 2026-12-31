using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ceres.UIElements
{
    /// <summary>
    /// Moves and resizes an absolutely positioned element and keeps it inside its bounds.
    /// </summary>
    public sealed class UIToolkitFloatingWindow : IDisposable
    {
        private readonly VisualElement _window;
        private readonly UIToolkitBindingScope _bindings = new();
        private Rect _desired;
        private Rect _bounds;

        public UIToolkitFloatingWindow(VisualElement window, VisualElement header, VisualElement resizeHandle = null)
        {
            _window = window ?? throw new ArgumentNullException(nameof(window));
            Bind(header ?? throw new ArgumentNullException(nameof(header)), false);
            if (resizeHandle != null) Bind(resizeHandle, true);
            _bindings.Callback<PointerDownEvent>(window, _ =>
            {
                if (_window.parent != null && _window.parent.IndexOf(_window) != _window.parent.childCount - 1) _window.BringToFront();
            }, TrickleDown.TrickleDown);
        }

        public event Action Changed;

        public Vector2 MinSize { get; set; } = new(200f, 120f);

        /// <summary>Current rectangle after clamping. The assigned rectangle is restored when the bounds grow again.</summary>
        public Rect Rect
        {
            get => Clamp(_desired);
            set
            {
                _desired = value;
                Apply();
            }
        }

        public Rect Bounds
        {
            get => _bounds;
            set
            {
                _bounds = value;
                Apply();
            }
        }

        public void Dispose() => _bindings.Dispose();

        private void Bind(VisualElement handle, bool resize)
        {
            int pointer = -1;
            Vector2 start = default;
            Rect initial = default;
            _bindings.Callback<PointerDownEvent>(handle, evt =>
            {
                if (evt.button != 0 || pointer != -1 || IsControl(evt.target as VisualElement, handle)) return;
                pointer = evt.pointerId;
                start = evt.position;
                initial = Rect;
                handle.CapturePointer(pointer);
                evt.StopPropagation();
            });
            _bindings.Callback<PointerMoveEvent>(handle, evt =>
            {
                if (evt.pointerId != pointer || !handle.HasPointerCapture(pointer)) return;
                Vector2 delta = (Vector2)evt.position - start;
                Rect = Clamp(resize ? new Rect(initial.position, Fit(initial.size + delta, initial.position)) : new Rect(initial.position + delta, initial.size));
                evt.StopPropagation();
            });
            _bindings.Callback<PointerUpEvent>(handle, evt =>
            {
                if (evt.pointerId == pointer) handle.ReleasePointer(pointer);
            });
            _bindings.Callback<PointerCaptureOutEvent>(handle, _ => pointer = -1);
        }

        // Growing past the edge stops there instead of pushing the window back.
        private Vector2 Fit(Vector2 size, Vector2 position) => Vector2.Min(size, _bounds.max - position);

        private static bool IsControl(VisualElement target, VisualElement handle)
        {
            for (; target != null && target != handle; target = target.parent)
            {
                if (target.focusable) return true;
            }
            return false;
        }

        private Rect Clamp(Rect rect)
        {
            if (_bounds.width <= 0f || _bounds.height <= 0f) return rect;
            rect.width = Mathf.Clamp(rect.width, Mathf.Min(MinSize.x, _bounds.width), _bounds.width);
            rect.height = Mathf.Clamp(rect.height, Mathf.Min(MinSize.y, _bounds.height), _bounds.height);
            rect.x = Mathf.Clamp(rect.x, _bounds.xMin, _bounds.xMax - rect.width);
            rect.y = Mathf.Clamp(rect.y, _bounds.yMin, _bounds.yMax - rect.height);
            return rect;
        }

        private void Apply()
        {
            Rect rect = Rect;
            _window.style.left = rect.x;
            _window.style.top = rect.y;
            _window.style.width = rect.width;
            _window.style.height = rect.height;
            Changed?.Invoke();
        }
    }
}
