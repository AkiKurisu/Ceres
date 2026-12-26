# Executable Functions

An executable function is a C# method that a graph can call as a node. There are three ways to expose one:

| Way | Use it for |
| --- | --- |
| `[ExecutableFunction]` on a method | Methods of your own components and objects |
| [Function library](./flow_function_library.md) | Static methods and Unity or third-party APIs |
| [Always-included assemblies](#always-included-assemblies) | All methods of an assembly, without attributes |

## Expose a method

Add `[ExecutableFunction]` to an instance method:

```csharp
using Ceres.Flow.Annotations;
using UnityEngine;

public class Door : MonoBehaviour
{
    /// <summary>
    /// Opens the door.
    /// </summary>
    /// <param name="speed">How fast the door opens.</param>
    [ExecutableFunction]
    public void Open(float speed)
    {
    }
}
```

The editor shows the XML comment as the tooltip of the node. Write a short `<summary>`, and add `<param>` and `<returns>` when the names are not clear enough.

## Rules

- A class and its base classes can have only one executable function with the same name and the same number of parameters. Give the others a different name.
- Overloads with a different number of parameters are allowed. Give them different labels with `[CeresLabel]`, otherwise the full method signature is shown.
- Generic methods are not supported. Create a [generic node](./flow_generic_node.md) instead.
- Use six parameters or fewer. With more, the node cannot save default values for its parameters and runs slower.

```csharp
[ExecutableFunction]
public static string Flow_UObjectGetName(UObject uObject) => uObject.name;

// Same name and parameter count as above would conflict, so the name is different.
[ExecutableFunction]
public static string Flow_ComponentGetName(Component component) => component.name;

[ExecutableFunction]
public static void Flow_DoSomething(string arg1) { }

[ExecutableFunction, CeresLabel("DoSomething with 2 Arguments")]
public static void Flow_DoSomething(string arg1, int arg2) { }
```

## Always-included assemblies

Methods of some assemblies are available without attributes. By default these are `Unity.*`, `UnityEngine` and `UnityEngine.*`.

Change the list in **Project Settings > Ceres > Flow > Always Included Assembly Wildcards**. Keep it short, because every matching method is added to the node search.

## Related guides

- [Function Libraries](./flow_function_library.md) for static methods and the options of `[ExecutableFunction]`
- [Graph Functions](./flow_graph_function.md) for functions built as graphs
- [Custom Nodes](./flow_custom_node.md) for nodes that need more than a method call
