# Built-in Nodes

Flow includes nodes for common logic, so you only write C# for what is specific to your game.

## Nodes

| Category | Nodes |
| --- | --- |
| Flow control | `Branch`, `Sequence`, `Switch on String`, `Switch on Int`, `Switch on Enum`, `Do Once`, `Do N`, `Flip Flop`, `Gate`, `MultiGate` |
| Loops | `For Loop`, `For Loop With Break`, `For Each Loop`, `While Loop` |
| Timing | `Delay`, `Retriggerable Delay`, `Delay Frames`, `Next Frame`, `Wait Until`, `Wait While`, `Timeout` |
| Array access | `Make Array`, `Get`, `Set`, `Length`, `First`, `Last`, `Random Element`, `Contains`, `Index Of`, `Is Valid Index` |
| Array changes | `Append`, `Insert`, `Remove At`, `Remove Item`, `Clear`, `Reverse`, `Shuffle` |
| Data | `Equals`, `Not Equals`, `Compare`, `Is Null`, `Is Not Null`, `Cast`, `Select` |
| Assets and configs | `Load Asset Async`, `Instantiate`, `Get Config` |
| Events | `Subscribe`, `Subscribe Event`, `Global Subscribe Event` |
| Logging | `Debug Log`, `Log String` |

## Function libraries

| Library | Functions for |
| --- | --- |
| `MathExecutableLibrary` | Numbers, booleans, vectors and quaternions |
| `UnityExecutableLibrary` | Objects, GameObjects, Transforms, Components, Random, Time, Physics and LayerMask |
| `TextExecutableLibrary` | Joining, formatting, replacing and hashing strings |
| `RxExecutableLibrary` | Subscriptions and their lifetime |
| `ResourceExecutableLibrary` | [Resource loading](./core_resource.md) |
| `SchedulerExecutableLibrary` | [Timers and frame counters](./core_schedulers.md) |
| `DataDrivenExecutableLibrary` | [Data Tables](./core_data_driven.md) |
| `ConfigsExecutableLibrary` | Saving [configs](./core_configs.md) |
| `CeresExecutableLibrary` | Ceres runtime settings |

[Gameplay](./gameplay_flow.md#gameplay-flow-integration) adds functions for worlds, levels, audio, effects and capture.

## Add your own

- [Function Libraries](./flow_function_library.md) expose C# methods as nodes.
- [Graph Functions](./flow_graph_function.md) reuse logic built as a graph.
- [Custom Nodes](./flow_custom_node.md) add nodes that wait, branch or keep state.
