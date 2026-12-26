# Generic Nodes

A generic node works with several types, such as `Cast to T` or `Get Component T`. You write two classes: the node, and a template that tells the editor which types to offer.

## Write the node

```csharp
using System;
using Ceres.Annotations;
using Ceres.Flow;
using Ceres.Graph;
using Cysharp.Threading.Tasks;
using UnityEngine;

[Serializable]
[CeresGroup("GameObject")]
[CeresLabel("Get Component {0}")]
public class FlowNode_GetComponentT<T> : ForwardNode where T : Component
{
    [InputPort, CeresLabel("Target")]
    public CeresPort<GameObject> target = new();

    [OutputPort(false), CeresLabel("")]
    public NodePort exec;

    [OutputPort(false), CeresLabel("Not Found")]
    public NodePort notFound;

    [OutputPort, CeresLabel("Component")]
    public CeresPort<T> component = new();

    protected override UniTask Execute(ExecutionContext executionContext)
    {
        component.Value = target.Value ? target.Value.GetComponent<T>() : null;
        executionContext.SetNext(component.Value ? exec : notFound);
        return UniTask.CompletedTask;
    }
}
```

`{0}` in the label is replaced by the selected type. Type constraints such as `where T : Component` work as usual.

## Write the template

Name the template after the node with the suffix `_Template`. Ceres finds it by this name. The template is only used by the graph editor, so put it in an Editor assembly.

```csharp
using System;
using System.Linq;
using Ceres.Annotations;
using Ceres.Graph;
using UnityEngine;

public class FlowNode_GetComponentT_Template : GenericNodeTemplate
{
    private static Type[] _componentTypes;

    // The node can be created without dragging from a port.
    public override bool RequirePort() => false;

    // The types offered in the node search.
    public override Type[] GetAvailableArguments(Type portValueType)
    {
        return _componentTypes ??= typeof(Component).Assembly
            .GetTypes()
            .Where(type => typeof(Component).IsAssignableFrom(type) && !type.IsAbstract)
            .ToArray();
    }

    // The type arguments of the node, in order.
    public override Type[] GetGenericArguments(Type portValueType, Type selectArgumentType)
    {
        return new[] { selectArgumentType };
    }

    protected override string GetGenericNodeBaseName(string label, Type[] argumentTypes)
    {
        return string.Format(label, CeresLabel.GetTypeName(argumentTypes[0]));
    }
}
```

| Method | Purpose |
| --- | --- |
| `RequirePort` | Return `true` when the node must be created by dragging from a port |
| `GetAvailableArguments` | Lists the types the user can select |
| `GetGenericArguments` | Returns the type arguments of the node |
| `GetGenericNodeBaseName` | Returns the title of the node |

`portValueType` is the type of the port that was dragged. It is `null` when no port was dragged.

## Use the type of a port

Return `true` from `RequirePort` when one type comes from the connected port. This is the template of a node `FlowNode_CastT<TFrom, TTo>` that casts the dragged value to a selected type:

```csharp
using System;
using System.Linq;
using Ceres.Annotations;
using Ceres.Graph;
using Ceres.Utilities;

public class FlowNode_CastT_Template : GenericNodeTemplate
{
    public override bool RequirePort() => true;

    public override Type[] GetAvailableArguments(Type portValueType)
    {
        return CeresPort.GetAssignedPortValueTypes()
            .Where(type => type.IsAssignableTo(portValueType) && type != portValueType)
            .ToArray();
    }

    public override Type[] GetGenericArguments(Type portValueType, Type selectArgumentType)
    {
        return new[] { portValueType, selectArgumentType };
    }

    protected override string GetGenericNodeBaseName(string label, Type[] argumentTypes)
    {
        return string.Format(label, CeresLabel.GetTypeName(argumentTypes[1]));
    }
}
```

In such a node, mark the source port with `[InputPort, HideInGraphEditor]`, so its value can only come from the connection.

## Related guides

- [Custom Nodes](./flow_custom_node.md) for base classes, ports and execution
- [Function Libraries](./flow_function_library.md) for returning a selected type without a generic node
