# Function Libraries

A function library exposes static C# methods to every graph. Use it to wrap Unity APIs, third-party APIs and shared game logic.

## Create a library

Derive a `partial` class from `ExecutableFunctionLibrary` and mark each method with `[ExecutableFunction]`:

```csharp
using Ceres.Annotations;
using Ceres.Flow.Annotations;
using Ceres.Flow.Utilities;
using UnityEngine;

namespace MyGame
{
    [CeresGroup("Gameplay")]
    public partial class GameplayFunctionLibrary : ExecutableFunctionLibrary
    {
        /// <summary>
        /// Calculates the distance between two points.
        /// </summary>
        /// <param name="pointA">The first point.</param>
        /// <param name="pointB">The second point.</param>
        /// <returns>The distance in world units.</returns>
        [ExecutableFunction, CeresLabel("Calculate Distance")]
        public static float Flow_CalculateDistance(Vector3 pointA, Vector3 pointB)
        {
            return Vector3.Distance(pointA, pointB);
        }
    }
}
```

| Requirement | Otherwise |
| --- | --- |
| The class is `partial` | The compiler reports `Ceres001` |
| The class is inside a namespace | Its functions work in the Editor but are missing in Player builds |
| Library class names are unique within an assembly | The source generator fails |

`[CeresGroup]` sets the category in the node search and `[CeresLabel]` sets the name of the node. A prefix such as `Flow_` keeps method names apart from your normal API. The [rules for executable functions](./flow_executable_function.md#rules) also apply here.

## Function options

| Option | Effect |
| --- | --- |
| `IsScriptMethod` | Shows the function as a method of the type of its first parameter |
| `IsSelfTarget` | Passes the owner of the graph as the first parameter by default. Needs `IsScriptMethod` |
| `DisplayTarget` | With `IsScriptMethod`, shows the target type on the node. The default is `true` |
| `ExecuteInDependency` | Evaluates the function when its result is needed, without an execution connection |
| `SearchName`, `SearchAliases` | Changes the search entry and adds comma-separated search words |

### Call a function on an object

```csharp
[ExecutableFunction(IsScriptMethod = true, IsSelfTarget = true), CeresLabel("GetName")]
public static string Flow_UObjectGetName(UObject uObject)
{
    return uObject.name;
}
```

### Return a value without an execution connection

```csharp
[ExecutableFunction(ExecuteInDependency = true), CeresLabel("Clamp")]
public static float Flow_Clamp(float value, float min, float max)
{
    return Mathf.Clamp(value, min, max);
}
```

Use `ExecuteInDependency` only for static functions whose result depends on their inputs. Functions that change something or depend on the order of execution should stay on the execution path.

### Let the graph choose the return type

Mark a `SerializedType<T>` parameter with `[ResolveReturn]`. The output port then has the type that is selected in the graph:

```csharp
[ExecutableFunction(IsScriptMethod = true, IsSelfTarget = true), CeresLabel("Get Component")]
public static Component Flow_GetComponent(
    GameObject target,
    [ResolveReturn] SerializedType<Component> componentType)
{
    return target ? target.GetComponent(componentType) : null;
}
```

`SerializedType<T>` is in the `Ceres.Serialization` namespace.

## Related guides

- [Built-in Nodes](./flow_builtin_nodes.md) for the libraries that Ceres includes
- [Custom Nodes](./flow_custom_node.md) for asynchronous nodes and custom execution paths
- [Code Generation](./flow_codegen.md#source-generator) for the code generated from a library
