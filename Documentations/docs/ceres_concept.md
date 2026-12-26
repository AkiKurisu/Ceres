# Architecture

Ceres has four layers. Each one builds on the previous, and you can use only the layers you need.

| Layer | Assembly | Provides |
| --- | --- | --- |
| Core | `Ceres` | Events, scheduling, configs, data, resources and other services |
| Graph | `Ceres.Graph` | Nodes, ports and variables that Flow is built on |
| Flow | `Ceres.Flow` | Visual scripting that runs on your C# APIs |
| Gameplay | `Ceres.Gameplay` | Worlds, Actors, levels and ready-made gameplay systems |

```text
Ceres → Ceres.Graph → Ceres.Flow → Ceres.Gameplay
```

A lower layer never depends on a higher one. UI Toolkit controls live in the separate `Ceres.UIElements` assembly.

## Find a module

| I want to | Start with |
| --- | --- |
| Script behavior visually | [Flow Quick Start](./flow_startup.md) |
| Structure a scene around Actors and services | [Gameplay](./gameplay.md) |
| Author items, characters or levels as rows | [Data Tables](./core_data_driven.md) |
| Tune settings and expose console variables | [Configs](./core_configs.md) |
| Translate the game | [Localization](./core_localization.md) |
| Save player data | [Serialization](./core_serialization.md) |
| Load assets by address | [Resource Loading](./core_resource.md) |
| Build downloadable content or DLC | [Content Pipeline](./core_content_pipeline.md) |
| Support mods | [Mods](./gameplay_mod.md) |
| Send messages between systems | [Events](./core_events.md) |
| Run delayed or repeated work | [Schedulers](./core_schedulers.md) |
| Run code before the first scene loads | [Modules](./core_modules.md) |
| Give players a settings screen | [Settings](./gameplay_settings.md) |

## Graph model

Flow graphs use the types of the Graph layer:

| Type | Role |
| --- | --- |
| `CeresGraph` | Owns the nodes, variables and connections and runs them |
| `CeresNode` | A unit of logic and its data |
| `CeresPort<T>` | Receives a typed value from another node |
| `NodePort` | Points to the node that runs next |
| `SharedVariable` | A value shared between nodes and graphs. It can be edited outside the graph and has no connections |

Graphs are saved as `CeresGraphData`, which contains `CeresNodeData` and `CeresPortData`.

![Variables](../resources/images/variables.png)

[Flow Concepts](./flow_concept.md) explains how these pieces run together.
