<div align="center">

![Ceres: write it in C#, wire it in a graph](./Documentations/resources/images/ceres_banner.png)

[![Release](https://img.shields.io/github/v/release/AkiKurisu/Ceres)](https://github.com/AkiKurisu/Ceres/releases)
[![License](https://img.shields.io/badge/license-MIT-blue)](./LICENSE)
[![Zhihu](https://img.shields.io/badge/知乎-AkiKurisu-0084ff?style=flat-square)](https://www.zhihu.com/people/akikurisu)
[![Bilibili](https://img.shields.io/badge/Bilibili-爱姬Kurisu-00A1D6?style=flat-square)](https://space.bilibili.com/20472331)

Ceres is a gameplay framework for Unity. Your C# methods and events become nodes<br>that you connect, debug and hot reload. Finished graphs generate C# for IL2CPP builds.

**[Quick Start](https://akikurisu.github.io/Ceres/docs/flow_startup.html)** · **[Documentation](https://akikurisu.github.io/Ceres/)** · **[Scripting API](https://akikurisu.github.io/Ceres/api/Ceres.html)**

</div>

> Ceres began with my indie games and student projects rather than commercial development, and I have kept evolving it since my student days into the foundation of my Unity projects. I hope you like it.

## More than a graph

![Actors and world services, typed data tables, game content with DLC and mods, and settings for players](./Documentations/resources/images/ceres_features.png)

Use only the parts you need:

- **[Flow](https://akikurisu.github.io/Ceres/docs/flow_concept.html):** visual scripting on top of your C# APIs
- **[Gameplay](https://akikurisu.github.io/Ceres/docs/gameplay.html):** worlds, Actors, levels, animation, audio and graphics
- **[Data](https://akikurisu.github.io/Ceres/docs/core_data_driven.html):** data tables, configs, localization and save files
- **[Content](https://akikurisu.github.io/Ceres/docs/core_content_pipeline.html):** Addressables builds, updates, DLC and [mods](https://akikurisu.github.io/Ceres/docs/gameplay_mod.html)
- **[Runtime services](https://akikurisu.github.io/Ceres/docs/core_events.html):** events, schedulers, tasks and pools
- **[UI](https://akikurisu.github.io/Ceres/docs/ui_toolkit.html):** UI Toolkit controls and a [settings window](https://akikurisu.github.io/Ceres/docs/settings_window.html)

## Install

Ceres requires Unity 2022.3 LTS or later.

1. Add [NuGetForUnity](https://github.com/GlitchEnzo/NuGetForUnity) from its git URL in Package Manager, then install `R3` version `1.3.0` from **NuGet > Manage NuGet Packages**:

   ```text
   https://github.com/GlitchEnzo/NuGetForUnity.git?path=/src/NuGetForUnity
   ```

2. Add UniTask and Ceres to `Packages/manifest.json`:

   ```json
   "dependencies": {
       "com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#2.5.3",
       "com.kurisu.ceres": "https://github.com/AkiKurisu/Ceres.git?path=Packages/com.kurisu.ceres"
   }
   ```

See [Installation](https://akikurisu.github.io/Ceres/docs/getting_started.html) for fixed versions and assembly references. The [Agent Plugin](https://akikurisu.github.io/Ceres/docs/agent_plugin.html) helps Codex or DotCraft work with Ceres.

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
