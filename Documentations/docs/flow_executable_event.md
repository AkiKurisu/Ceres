# Executable Events

An event is where a graph starts running. Flow has three kinds:

| Event | Use it when |
| --- | --- |
| [Execution event](#execution-event) | The graph defines the event itself |
| [Implementable event](#implementable-event) | C# calls a method and the graph implements it |
| [Custom event](#custom-event) | C# sends typed data to any graph that listens |

## Execution Event

An `ExecutionEvent` is created in the graph. Double-click the node to rename it.

![Execution Event](../resources/images/flow_execution_event.png)

The search window creates events without parameters. To get an event with parameters, drag from a port of type `EventDelegate<>`.

![Drag delegate port](../resources/images/drag_delegate_port.png)

Ports of type `Action<>` work the same way through [port conversion](./flow_advanced.md#implicit-port-conversion).

![Drag action port](../resources/images/drag_delegate_port_action.png)

## Implementable Event

Mark a method of the [container](./flow_runtime_architecture.md) with `[ImplementableEvent]`. When C# or Unity calls the method, the graph runs.

```csharp
using Ceres.Flow;
using Ceres.Flow.Annotations;

public class FlowTest : FlowGraphObject
{
    [ImplementableEvent]
    public void Awake()
    {
    }

    [ImplementableEvent]
    public void PrintFloat(float data)
    {
    }

    [ImplementableEvent]
    public void ExecuteTest(string data)
    {
    }
}
```

![Implementable Event](../resources/images/flow_implementable_event.png)

The body can also contain C# code. See [IL Post Process](./flow_codegen.md#il-post-process) for the order in which they run.

## Custom Event

A custom event is a C# class that carries data to a graph. The container does not need a matching method.

Mark the class with `[ExecutableEvent]` and put it inside a namespace. Ceres generates no nodes for events outside a namespace.

```csharp
using Ceres.Events;
using Ceres.Flow;
using Ceres.Flow.Annotations;
using UnityEngine;

namespace MyGame
{
    [ExecutableEvent]
    public class DamageBoxEvent : EventBase<DamageBoxEvent>
    {
        public Collision Collision { get; private set; }

        [ExecutableEvent]
        public static DamageBoxEvent Create(Collision collision)
        {
            var evt = GetPooled();
            evt.Collision = collision;
            return evt;
        }
    }

    public class DamageBox : MonoBehaviour
    {
        private void OnCollisionEnter(Collision other)
        {
            using var evt = DamageBoxEvent.Create(other);
            GetComponentInParent<FlowGraphObject>().SendEvent(evt);
        }
    }
}
```

![Custom Event](../resources/images/flow_custom_event.png)

- The event node starts the graph and has one output port for each public property.
- `[ExecutableEvent]` on the static `Create` method adds a second node that creates the event in a graph.

Custom events use the [Ceres event system](./core_events.md).

## Related guides

- [Executable Functions](./flow_executable_function.md) for calling C# from a graph
- [Graph Containers](./flow_runtime_architecture.md) for the objects that run a graph
