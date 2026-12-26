# Graph Containers

A container is the object that owns a Flow graph. Choose one by where the graph should be stored.

| Container | Graph is stored in | Use it for |
| --- | --- | --- |
| `FlowGraphObject` | The component | Behavior of one GameObject or prefab |
| `FlowGraphInstanceObject` | A separate `FlowGraphAsset` | One graph shared by many components |
| `FlowGraphScriptableObject` | The ScriptableObject | Skills, buffs, dialogue and other logic assets |
| [Actor](./gameplay_flow.md) | The Actor or a `FlowGraphAsset` | Gameplay objects in a `GameWorld` |
| [Your own class](#use-your-own-base-class) | Your class | Classes that need a different base class |

## FlowGraphObject

`FlowGraphObject` is a `MonoBehaviour`. Derive from it and edit the graph from the Inspector, as shown in [Quick Start](./flow_startup.md).

The base class releases the graph in `OnDestroy`. If your class declares its own `OnDestroy`, call `ReleaseGraph()` in it.

## FlowGraphAsset

`FlowGraphAsset` is a graph saved as an asset, so several objects can use it. Create it with **Create > Ceres > Flow Graph Asset** and set its **Runtime Type** to the class that will run it.

![FlowGraphAsset](../resources/images/flow_graph_asset.png)

The editor then treats that type as the owner of the graph. In this example the type is `Actor`, so the `Self Reference` node returns an `Actor`.

![Self Reference returns an Actor](../resources/images/flow_graph_asset_personate.png)

## FlowGraphInstanceObject

`FlowGraphInstanceObject` is a component that runs a `FlowGraphAsset`:

```csharp
using Ceres.Flow;
using Ceres.Flow.Annotations;

public class TestInstanceObject : FlowGraphInstanceObject
{
    [ImplementableEvent]
    public void Awake()
    {
    }
}
```

1. Create a `FlowGraphAsset` and set its **Runtime Type** to `TestInstanceObject`.
2. Open the graph and implement `Awake`.

    ![Implement Awake in the asset](../resources/images/flow_graph_instance_object_sample.png)

3. Add the `TestInstanceObject` component to a GameObject and assign the asset.

`Awake` runs when you enter Play Mode.

## FlowGraphScriptableObject

Derive from `FlowGraphScriptableObject` to put logic in a ScriptableObject. Each asset has its own graph.

## Use your own base class

When a class cannot derive from the types above, make it `partial`, implement `IFlowGraphContainer` and add `[GenerateFlow]`. Ceres generates the rest. The class must be inside a namespace.

```csharp
using Ceres.Flow;
using Ceres.Flow.Annotations;

namespace MyGame
{
    [GenerateFlow]
    public partial class Door : InteractableBase, IFlowGraphContainer
    {
    }
}
```

## Related guides

- [Executable Events](./flow_executable_event.md) for starting graph logic from C#
- [Actor Flow](./gameplay_flow.md) for choosing the graph of an Actor
- [Code Generation](./flow_codegen.md) for running a graph as generated C#
