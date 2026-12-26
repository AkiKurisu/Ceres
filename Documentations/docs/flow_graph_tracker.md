# Graph Tracker

`FlowGraphTracker` tells you when each node starts and finishes. Use it for logs and measurements that the [Flow debugger](./flow_debugging.md) does not show.

## Log a graph

`FlowGraphDependencyTracker` logs every node and its dependencies. `Auto()` makes it active until the end of the `using` block:

```csharp
using Ceres.Flow;
using Ceres.Flow.Annotations;

public class MyFlowObject : FlowGraphObject
{
    [ImplementableEvent]
    private void Start()
    {
        using (new FlowGraphDependencyTracker(this.GetRuntimeFlowGraph()).Auto())
        {
            this.ProcessEvent();
        }
    }
}
```

```text
Enter node >>> [FlowNode_Log](abc123)
Find dependency node [FlowNode_GetVariable](def456)
Exit node <<< [FlowNode_Log](abc123)
```

## Write your own tracker

Override `EnterNode` and `ExitNode`. This tracker counts how often each node runs:

```csharp
using System.Collections.Generic;
using Ceres.Flow;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class NodeCountTracker : FlowGraphTracker
{
    private readonly Dictionary<string, int> _counts = new();

    public override UniTask EnterNode(ExecutableNode node)
    {
        string name = node.GetTypeName();
        _counts.TryGetValue(name, out int count);
        _counts[name] = count + 1;
        return UniTask.CompletedTask;
    }

    public override void Dispose()
    {
        foreach (var pair in _counts)
        {
            Debug.Log($"{pair.Key}: {pair.Value}");
        }

        base.Dispose();
    }
}
```

```csharp
using (new NodeCountTracker().Auto())
{
    this.ProcessEvent();
}
```

## Good to know

- Only one tracker is active at a time. It receives the nodes of every running graph.
- `Auto()` disposes the tracker at the end of the block. For graphs that wait, use `FlowGraphTracker.SetActiveTracker(tracker)` and call `Dispose` when you are done.
- Trackers run for every node, so keep them fast. Define `CERES_DISABLE_TRACKER` to remove the calls from a build.
