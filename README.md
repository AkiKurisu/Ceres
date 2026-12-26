<div align="center">

[![Release](https://img.shields.io/github/v/release/AkiKurisu/Ceres)](https://github.com/AkiKurisu/Ceres/releases)
[![License](https://img.shields.io/badge/license-MIT-blue)](./LICENSE)
[![Zhihu](https://img.shields.io/badge/知乎-AkiKurisu-0084ff?style=flat-square)](https://www.zhihu.com/people/akikurisu)
[![Bilibili](https://img.shields.io/badge/Bilibili-爱姬Kurisu-00A1D6?style=flat-square)](https://space.bilibili.com/20472331)

![banner](./Documentations/resources/images/ceres_banner.png)

Ceres is my personal Unity framework designed with visual scripting and flexible workflows.

> Ceres began with my indie games and student projects rather than commercial development, and I have kept evolving it since my student days into the foundation of my Unity projects. I hope you like it.

</div>

## Why Ceres?

Ceres is a C#-first Unity framework: write systems in C#, compose and iterate them in visual scripting, and ship generated C# where performance matters.

![Ceres architecture](./Documentations/resources/images/ceres_architecture.svg)

- **C#-first visual scripting:** expose C# APIs to Flow graphs, debug and hot-reload them, and generate C# for IL2CPP builds.
- **Actor-based gameplay:** a lightweight world of Actors, Components and lifecycle-managed services that projects extend.
- **Data-driven iteration:** typed data tables and layered configs, tunable live through console variables.
- **Production pipeline:** repeatable Addressables content builds, incremental updates and packages mounted at runtime.

## Install

Ceres requires Unity 2022.3 LTS or later and is developed on Unity 6.

1. In **Window > Package Manager**, choose **+ > Add package from git URL** and add [NuGetForUnity](https://github.com/GlitchEnzo/NuGetForUnity):

   ```text
   https://github.com/GlitchEnzo/NuGetForUnity.git?path=/src/NuGetForUnity
   ```

2. Open **NuGet > Manage NuGet Packages** and install `R3` version `1.3.0`.

3. Add UniTask and Ceres to `Packages/manifest.json`:

   ```json
   "dependencies": {
       "com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#2.5.3",
       "com.kurisu.ceres": "https://github.com/AkiKurisu/Ceres.git?path=Packages/com.kurisu.ceres"
   }
   ```

[Installation](https://akikurisu.github.io/Ceres/docs/getting_started.html) covers pinning a version and assembly references.

## Get Started

- [Quick Start](https://akikurisu.github.io/Ceres/docs/flow_startup.html): build your first Flow graph in a few minutes.
- [Architecture](https://akikurisu.github.io/Ceres/docs/ceres_concept.html): see what each layer provides and which one you need.
- [Agent Plugin](https://akikurisu.github.io/Ceres/docs/agent_plugin.html): help Codex or DotCraft work with Ceres.
- [Documentation](https://akikurisu.github.io/Ceres/) and [Scripting API](https://akikurisu.github.io/Ceres/api/Ceres.html).

## Modules

![Flow](./Documentations/resources/images/ceres_flow.png)

| Module | What it gives you |
| --- | --- |
| [Flow](https://akikurisu.github.io/Ceres/docs/flow_concept.html) | Event-driven visual scripting on top of your C# APIs, with debugging, hot reload and C# generation |
| [Gameplay](https://akikurisu.github.io/Ceres/docs/gameplay.html) | Worlds, Actors, levels, animation, audio, graphics, capture and mods |
| [Data](https://akikurisu.github.io/Ceres/docs/core_data_driven.html) | Data Tables, layered configs, localization and save files |
| [Content](https://akikurisu.github.io/Ceres/docs/core_content_pipeline.html) | Addressables loading, content builds, updates and standalone packages |
| [Runtime services](https://akikurisu.github.io/Ceres/docs/core_events.html) | Events, schedulers, tasks, pools and startup modules |
| [UI](https://akikurisu.github.io/Ceres/docs/ui_toolkit.html) | UI Toolkit controls, Editor preview and a player settings window |

## Ecosystem

[Next-Gen-Dialogue](https://github.com/AkiKurisu/Next-Gen-Dialogue) is an AI-powered visual dialogue designer for Unity.

## Articles

Technical articles about Ceres, in Chinese.

- [如何设计一个Unity可视化脚本框架（一）](https://zhuanlan.zhihu.com/p/20500696157)
- [如何设计一个Unity可视化脚本框架（二）](https://zhuanlan.zhihu.com/p/20711259559)
- [如何设计一个Unity可视化脚本框架（三）](https://zhuanlan.zhihu.com/p/23323693948)
- [让Unity IL2CPP下的反射性能提高100倍的方法](https://zhuanlan.zhihu.com/p/25806713882)

## License

[MIT](./LICENSE)
