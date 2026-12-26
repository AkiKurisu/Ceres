# Installation

Ceres is a Unity package installed from Git. It requires Unity 2022.3 LTS or later.

Install the two dependencies first. Unity cannot resolve UniTask for you, and Ceres does not compile without R3.

## 1. Install R3

Open **Window > Package Manager**, choose **+ > Add package from git URL** and add [NuGetForUnity](https://github.com/GlitchEnzo/NuGetForUnity):

```text
https://github.com/GlitchEnzo/NuGetForUnity.git?path=/src/NuGetForUnity
```

Then open **NuGet > Manage NuGet Packages**, search for `R3` and install version `1.3.0`. Ceres already includes the Unity part of R3, so do not add the `R3.Unity` package.

## 2. Add UniTask and Ceres

Add both packages to `Packages/manifest.json`:

```json
"dependencies": {
    "com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#2.5.3",
    "com.kurisu.ceres": "https://github.com/AkiKurisu/Ceres.git?path=Packages/com.kurisu.ceres"
}
```

You can also add the two URLs through Package Manager. Add UniTask first.

To stay on one version of Ceres, append a [release](https://github.com/AkiKurisu/Ceres/releases) tag to its URL, for example `#v1.3.0`.

When the project compiles without errors and the **Tools > Ceres** menu appears, Ceres is ready.

## 3. Reference the assemblies

Scripts without an assembly definition can use Ceres right away. If your code has its own `.asmdef`, reference the assemblies it uses:

| Assembly | Reference it for |
| --- | --- |
| `Ceres` | Core services, data and content |
| `Ceres.Graph`, `Ceres.Flow` | Flow graphs, functions, events and nodes |
| `Ceres.Gameplay` | Worlds, Actors and gameplay systems |
| `Ceres.UIElements`, `Ceres.Settings.UI` | UI Toolkit controls and the settings window |
| `UniTask`, `R3.Unity` | Async methods and reactive properties used by Ceres APIs |

## Optional requirements

- [Graphics](./gameplay_graphics.md) needs Universal Render Pipeline 14.0.12 or later.
- [Content Pipeline](./core_content_pipeline.md) builds need Addressables 2.9 or 4.2. Ceres installs Addressables as a dependency, but the default version can be older.

## Next steps

- [Quick Start](./flow_startup.md): build your first Flow graph.
- [Architecture](./ceres_concept.md): find the layer and module you need.
- [Agent Plugin](./agent_plugin.md): help coding agents work with Ceres.
