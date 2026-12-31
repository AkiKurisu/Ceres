using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ceres.UIElements
{
    /// <summary>
    /// Modal confirmation. While open it covers its host and blocks everything underneath.
    /// </summary>
    public sealed class UIToolkitDialog : VisualElement
    {
        private readonly VisualElement _host;
        private readonly Label _message;
        private readonly UIToolkitButton _confirm;
        private readonly UIToolkitButton _cancel;
        private Action _confirmed;

        public UIToolkitDialog(VisualElement host)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            AddToClassList("ceres-overlay");
            AddToClassList("ceres-overlay--modal");
            var panel = new VisualElement();
            panel.AddToClassList("ceres-dialog");
            _message = new Label();
            _message.AddToClassList("ceres-dialog__message");
            var actions = new VisualElement();
            actions.AddToClassList("ceres-dialog__actions");
            _cancel = new UIToolkitButton();
            _confirm = new UIToolkitButton();
            _confirm.AddToClassList("ceres-dialog__confirm");
            actions.Add(_cancel);
            actions.Add(_confirm);
            panel.Add(_message);
            panel.Add(actions);
            Add(panel);

            _cancel.clicked += Close;
            _confirm.clicked += () =>
            {
                Action confirmed = _confirmed;
                Close();
                confirmed?.Invoke();
            };
            RegisterCallback<PointerDownEvent>(evt => evt.StopPropagation());
            RegisterCallback<WheelEvent>(evt => evt.StopPropagation());
            RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Escape) return;
                Close();
                evt.StopPropagation();
            });
        }

        public bool IsOpen => parent != null;

        public void Open(string message, string confirmText, string cancelText, Action confirmed, bool destructive = false)
        {
            _message.text = message;
            _confirm.text = confirmText;
            _cancel.text = cancelText;
            _confirm.Variant = destructive ? UIToolkitButtonVariant.Danger : UIToolkitButtonVariant.Primary;
            _confirmed = confirmed;
            _host.Add(this);
            BringToFront();
            _cancel.Focus();
        }

        /// <summary>Closes without confirming.</summary>
        public void Close()
        {
            _confirmed = null;
            RemoveFromHierarchy();
        }
    }
}
