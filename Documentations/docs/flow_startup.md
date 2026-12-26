# Quick Start

This guide prints "Hello World!" from a Flow graph. You need a project with [Ceres installed](./getting_started.md).

## Write the C# side

Create `MyFlowObject.cs`. `FlowGraphObject` is a `MonoBehaviour` that stores a graph, and `[ImplementableEvent]` lets the graph implement the method:

```csharp
using Ceres.Flow;
using Ceres.Flow.Annotations;

public class MyFlowObject : FlowGraphObject
{
    [ImplementableEvent]
    private void Start()
    {
    }
}
```

## Build the graph

1. Create a GameObject in the scene and add the `MyFlowObject` component to it.

2. Click **Open Flow Graph** in the Inspector.

    ![Open Flow Graph](../resources/images/flow_quick_start_1.png)

3. Right-click the graph and select **Create Node > Select Events > Implement Start**.

    ![Create Node](../resources/images/flow_quick_start_2.png)

4. Open **Create Node** again, search for `Log String`, and connect the execution output of `Start` to it.

5. Enter `Hello World!` in the **In String** field.

    ![Log String](../resources/images/flow_quick_start_3.png)

6. Save the graph from the toolbar and enter Play Mode. The Console shows "Hello World!".

## Next steps

- [Flow Concepts](./flow_concept.md) explains events, functions and execution order.
- [Executable Functions](./flow_executable_function.md) lets graphs call your own C# methods.
- [Executable Events](./flow_executable_event.md) lets C# start graph logic with typed data.
- [Debugging](./flow_debugging.md) covers breakpoints, port values and hot reload.
