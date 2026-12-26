# Settings Window

`SettingsWindowHost` shows your [settings](./gameplay_settings.md) in a window that you design in UXML. Ceres creates the tabs and rows, and your UXML and USS decide how they look.

The component is in the `Ceres.Settings.UI` assembly.

## Set up the window

1. Create the window UXML with the [elements below](#window-elements).
2. Create one UXML [template](#templates) for each kind of row.
3. Add a `UIDocument` that uses the window UXML to a GameObject, add `SettingsWindowHost` next to it, and assign the templates.
4. Open the window from your game:

```csharp
host.Text = new SettingsWindowText { ConfirmMessage = "Reverting in {0} seconds." };
host.Open("graphics");
```

`Open` without a page shows the page that was open last. `Cancel()` reverts a pending confirmation first and otherwise closes the window. `IsOpen` and `OpenChanged` report the state. The host survives scene loads.

Set `TextSource` instead of `Text` when the wording should follow the [language](./core_localization.md). `Touch` selects the touch layout and defaults to the device.

## Window elements

| Name | Type | Role |
| --- | --- | --- |
| `settings-root` | VisualElement | Shown while open. Start it with `display: none`. Receives `ceres-touch` in touch layouts |
| `settings-nav` | VisualElement or ScrollView | Receives one tab per page |
| `settings-content` | VisualElement or ScrollView | Receives the pages |
| `settings-detail` | VisualElement | Detail area of the focused setting |
| `settings-detail-title`, `settings-detail-description`, `settings-detail-reason`, `settings-detail-restart` | Label | Detail text |
| `settings-detail-impact` | VisualElement | Receives one impact template per declared cost |
| `settings-detail-preview` | VisualElement | Optional. Shows the focused setting's preview image as its background |
| `settings-close`, `settings-reset-page`, `settings-revert`, `settings-apply` | Button | Window actions. Apply shows while values are staged |
| `settings-confirm` | VisualElement | Shown during a confirmation countdown |
| `settings-confirm-message` | Label | Countdown prompt |
| `settings-confirm-keep`, `settings-confirm-revert` | Button | Confirmation actions |

Add the class `settings-safe-area` to elements whose content must avoid notches and rounded corners. Ceres sets the padding of these elements, so put your own spacing on their children.

## Templates

Assign one template for each kind of element that Ceres creates:

| Template | Required elements |
| --- | --- |
| `tab` | Button `settings-tab` |
| `section` | Label `settings-section` |
| `impact` | Label `settings-impact-name`, Label `settings-impact-level` |
| `toggle` | `settings-row`, Label `settings-row-label`, Toggle `settings-row-toggle` |
| `slider` | `settings-row`, Label `settings-row-label`, Slider `settings-row-slider`, optional Label `settings-row-value`, optional Toggle `settings-row-toggle` for a companion toggle (`WithToggle`) |
| `choice`, `choiceList` | `settings-row`, Label `settings-row-label`, an `ISettingsChoiceControl` named `settings-row-choice` |
| `action` | `settings-row`, Label `settings-row-label`, Button `settings-row-button` |

Every row template may add a Label `settings-row-detail` for an inline
description. For styling, Ceres toggles the classes `settings-row--focused`,
`settings-row--disabled`, `settings-tab--selected` and
`settings-section--first`.

## Preview images

A setting or an option can name a preview image by key. Keys are plain strings, and
your project decides which image each key stands for.

```csharp
lighting.Add(new ToggleSetting("graphics.ssao", "Ambient occlusion").WithPreview("graphics.ssao"));
lighting.Add(new ChoiceSetting<int>("graphics.gi", "Global illumination")
    .Option(0, "Off", preview: "graphics.gi.off")
    .Option(1, "Screen space", preview: "graphics.gi.ssgi"));
```

Assign an `ISettingsPreviewSource` to `host.PreviewSource` to supply the images:

```csharp
using System.Threading;
using Ceres.Settings.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;

public sealed class PreviewImages : ISettingsPreviewSource
{
    public async UniTask<Texture2D> LoadAsync(string key, CancellationToken cancellationToken)
    {
        // Return null when there is no image for the key.
        return await LoadFromYourContent(key, cancellationToken);
    }

    public void Release(string key) => ReleaseFromYourContent(key);
}
```

The window shows the image in `settings-detail-preview`. For a choice, it uses
the option under the pointer, then the selected option, then the setting's own
key. The element is hidden when no image applies. Images load on first use, stay
cached while the window is open and are released when it closes. A choice
control reports the option under the pointer by implementing
`ISettingsChoiceHighlight`. Without it, the image follows the selected option.
The touch layout shows no previews.
