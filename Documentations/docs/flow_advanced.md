# Conversion and Stripping

This page covers how ports of different types connect, and how to keep the types your graphs use in IL2CPP builds.

Looking for something else? See [Generic Nodes](./flow_generic_node.md), [port arrays](./flow_custom_node.md#nodes-with-a-variable-number-of-ports) or [Graph Functions](./flow_graph_function.md).

## Implicit port conversion

Ports of reference types connect when one type derives from the other. For example, a `MonoBehaviour` output connects to a `Component` input.

Register other conversions yourself, such as those between structs and numbers. Do it both in the Editor and at runtime, so the graph editor and the game know about them:

```csharp
using Ceres.Graph;
using UnityEngine;

public readonly struct Health
{
    public readonly float Value;

    public Health(float value) => Value = value;
}

public static class PortConversions
{
    [RuntimeInitializeOnLoadMethod]
#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
#endif
    private static void Register()
    {
        CeresPort<Health>.MakeCompatibleTo<float>(health => health.Value);
        CeresPort<float>.MakeCompatibleTo<Health>(value => new Health(value));
    }
}
```

## Type preservation

IL2CPP builds remove code that seems unused, which can include types that only your graphs use. Ceres records the types used in nodes while you edit graphs, and writes them to a temporary `link.xml` when you build.

To see or edit the list, open **Project Settings > Ceres > Graph** and look at **Preserved Types**.

Add types from an Editor script with `CeresLinker`:

```csharp
using Ceres.Editor.Graph;
using UnityEditor;

public static class PreserveGameTypes
{
    [MenuItem("My Game/Preserve Graph Types")]
    private static void Preserve()
    {
        var linker = new CeresLinker();
        linker.LinkType(typeof(MyCustomClass));
        linker.Save();
    }
}
```

`CeresLinker` ignores value types, generic types and Unity object types. Preserve those with your own `link.xml` or `[Preserve]` when you need them.

## Related guides

- [Custom Nodes](./flow_custom_node.md) for writing nodes in C#
- [Code Generation](./flow_codegen.md) for running graphs as C#
