# Custom Nodes

Write a custom node when a [function](./flow_executable_function.md) is not enough, for example when the node waits, chooses between several outputs, keeps state or has a variable number of ports.

## Choose a base class

| Base class | Override | Use it for |
| --- | --- | --- |
| `FlowNode` | `LocalExecute` | Nodes that do something and continue. The `exec` output is included |
| `ForwardNode` | `Execute` | Nodes that wait or choose the next node. The execution input is included |
| `ExecutableNode` | `Execute` | Nodes without an execution input |

Mark every node with `[Serializable]`.

## A simple node

```csharp
using System;
using Ceres.Annotations;
using Ceres.Flow;
using Ceres.Graph;

[Serializable]
[CeresGroup("Math")]
[CeresLabel("Add")]
[NodeInfo("Adds two numbers.")]
public class FlowNode_Add : FlowNode
{
    [InputPort, CeresLabel("A")]
    public CeresPort<float> a = new();

    [InputPort, CeresLabel("B")]
    public CeresPort<float> b = new();

    [OutputPort, CeresLabel("Result")]
    public CeresPort<float> result = new();

    protected override void LocalExecute(ExecutionContext executionContext)
    {
        result.Value = a.Value + b.Value;
    }
}
```

| Attribute | Purpose |
| --- | --- |
| `[InputPort]` | Data input |
| `[OutputPort]` | Data output |
| `[OutputPort(false)]` | Execution output that connects to one node |
| `[CeresLabel]` | Name of the node or port |
| `[CeresGroup]` | Category in the node search |
| `[NodeInfo]` | Tooltip of the node |
| `[HideInGraphEditor]` | Hides a field. On an input port, the value can only come from a connection |

The value passed to `new CeresPort<T>(value)` is the default of an input.

## Choose the next node

Override `Execute` and call `SetNext` with the port to continue from. When that port is not connected, the chain ends.

```csharp
using System;
using Ceres.Annotations;
using Ceres.Flow;
using Ceres.Graph;
using Cysharp.Threading.Tasks;

[Serializable]
[CeresGroup("Flow Control")]
[CeresLabel("Is Positive")]
public class FlowNode_IsPositive : ForwardNode
{
    [InputPort, CeresLabel("Value")]
    public CeresPort<float> value = new();

    [OutputPort(false), CeresLabel("True")]
    public NodePort trueExec;

    [OutputPort(false), CeresLabel("False")]
    public NodePort falseExec;

    protected override UniTask Execute(ExecutionContext executionContext)
    {
        executionContext.SetNext(value.Value > 0f ? trueExec : falseExec);
        return UniTask.CompletedTask;
    }
}
```

## Wait in a node

`Execute` can be asynchronous. Pass a cancellation token, so waiting stops when the owner of the graph is destroyed:

```csharp
using System;
using Ceres.Annotations;
using Ceres.Flow;
using Ceres.Graph;
using Cysharp.Threading.Tasks;
using UnityEngine;

[Serializable]
[CeresGroup("Utilities")]
[CeresLabel("Wait Seconds")]
public class FlowNode_WaitSeconds : ForwardNode
{
    [InputPort, CeresLabel("Duration")]
    public CeresPort<float> duration = new(1f);

    [OutputPort(false), CeresLabel("")]
    public NodePort exec;

    protected override async UniTask Execute(ExecutionContext executionContext)
    {
        var cancellationToken = executionContext.Context is Component component
            ? component.GetCancellationTokenOnDestroy()
            : default;

        await UniTask.Delay(TimeSpan.FromSeconds(duration.Value), cancellationToken: cancellationToken);
        executionContext.SetNext(exec);
    }
}
```

`System.Threading` also has a type named `ExecutionContext`. If you import that namespace, add `using ExecutionContext = Ceres.Flow.ExecutionContext;`.

## Nodes with a variable number of ports

Implement `IPortArrayNode` to let the user add and remove ports. A node can have one port array.

```csharp
using System;
using Ceres.Annotations;
using Ceres.Flow;
using Ceres.Graph;
using Cysharp.Threading.Tasks;
using UnityEngine;

[Serializable]
[CeresGroup("Flow Control")]
[CeresLabel("Run All")]
public class FlowNode_RunAll : ForwardNode, ISerializationCallbackReceiver, IPortArrayNode
{
    // DefaultLength is the number of ports on a new node.
    [OutputPort(false), CeresLabel("Then"), CeresMetadata("DefaultLength = 2")]
    public NodePort[] outputs;

    [HideInGraphEditor]
    public int outputCount;

    protected override async UniTask Execute(ExecutionContext executionContext)
    {
        foreach (var output in outputs)
        {
            await executionContext.Forward(output);
        }
    }

    public void OnBeforeSerialize()
    {
    }

    public void OnAfterDeserialize()
    {
        outputs = new NodePort[outputCount];
        for (int i = 0; i < outputCount; i++)
        {
            outputs[i] = new NodePort();
        }
    }

    public int GetPortArrayLength() => outputCount;

    public string GetPortArrayFieldName() => nameof(outputs);

    public void SetPortArrayLength(int newLength) => outputCount = newLength;
}
```

## Execution context

| Member | Purpose |
| --- | --- |
| `Graph` | The running graph |
| `Context` | The Unity object that owns the graph |
| `SetNext(port)` | Continues from the port after this node has finished |
| `Forward(port)` | Runs the connected nodes now. Await it before you continue |
| `GetEvent()`, `GetEventT<T>()` | The event that started the graph |

## Support generated C#

Graphs that use the [Generated C# Runtime](./flow_codegen.md#generated-c-runtime) need a generator for each custom node. Without one, C# generation fails for the graph.

Put the generator in an Editor assembly:

```csharp
using System;
using Ceres.Editor.Flow.CodeGen;

[CustomNodeGenerator(typeof(FlowNode_Add))]
public sealed class FlowNode_AddGenerator : NodeGenerator<FlowNode_Add>
{
    public override void GenerateForward(FlowNode_Add node, NodeGenerationContext context)
    {
        string a = context.GetValueExpression(node, nameof(node.a), typeof(float));
        string b = context.GetValueExpression(node, nameof(node.b), typeof(float));
        string result = context.EnsureOutputSlot(node, nameof(node.result), typeof(float));

        context.Emit($"{context.Indent}{context.FrameVar}.{result} = {a} + {b};");
        context.GenerateDefaultNext(node);
    }

    public override bool TryGetOutputSlot(FlowNode_Add node, string portId, NodeGenerationContext context,
        out Type outputType, out string slotField)
    {
        outputType = null;
        slotField = null;
        if (portId != nameof(node.result)) return false;

        outputType = typeof(float);
        slotField = context.EnsureOutputSlot(node, portId, outputType);
        return true;
    }
}
```

## Related guides

- [Generic Nodes](./flow_generic_node.md) for nodes that work with several types
- [Function Libraries](./flow_function_library.md) for simple calls without a node class
- [Graph Tracker](./flow_graph_tracker.md) for observing nodes while a graph runs
