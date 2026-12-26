# Code Generation

Ceres generates code in three places. The first two always work in the background, and the third is an option for each graph.

| Feature | What it does |
| --- | --- |
| [IL Post Process](#il-post-process) | Connects `[ImplementableEvent]` methods to the graph |
| [Source Generator](#source-generator) | Registers functions, events and graph containers |
| [Generated C# Runtime](#generated-c-runtime) | Runs a whole graph as C# |

## Generated C# Runtime

Generated C# Runtime turns a graph into a C# class. Use it for graphs that run often or need the best performance in IL2CPP builds. You can keep editing the graph as usual.

1. Open the graph and turn on **Generated C# Runtime** in the Graph Inspector on the right.
2. Click **Generate C# Runtime**.
3. Generate again after you change the graph.

To generate several graphs at once, use **Tools > Ceres > Flow > Generate C# Runtime** and choose **Selected Assets**, **Selected Objects** or **All Enabled Assets**.

The files are written to `Assets/Ceres.Generated`.

| Generated code is | In the Editor | In a build |
| --- | --- | --- |
| Up to date | Used | Used |
| Missing or outdated | The normal graph runs instead | The build fails |

Custom nodes need a generator. See [Support generated C#](./flow_custom_node.md#support-generated-c).

## IL Post Process

Ceres adds a call to the graph at the start of each [`[ImplementableEvent]`](./flow_executable_event.md#implementable-event) method when it compiles. The rest of the method runs as well:

```csharp
[ImplementableEvent, ExecutableFunction]
public void ExecuteTest(string data)
{
    Debug.Log("Implement ExecuteTest");
}
```

![The compiled method](../resources/images/flow_ilpp_bridge.png)

To decide yourself when the graph runs, call `this.ProcessEvent()` in the method. Ceres then adds nothing:

```csharp
[ImplementableEvent]
public void Test()
{
    var stopwatch = System.Diagnostics.Stopwatch.StartNew();
    this.ProcessEvent();
    Debug.Log($"{nameof(Test)} used: {stopwatch.ElapsedMilliseconds}ms");
}
```

Recent versions of Rider can show the compiled IL directly.

![View IL](../resources/images/rider_il.png)

## Source Generator

For each [function library](./flow_function_library.md), Ceres generates code that registers the functions as function pointers, so calling them needs no reflection:

```csharp
[CompilerGenerated]
public partial class GameplayFunctionLibrary
{
    protected override unsafe void CollectExecutableFunctions()
    {
        RegisterExecutableFunctionPtr<GameplayFunctionLibrary>(
            nameof(Flow_CalculateDistance), 2,
            (delegate* <Vector3, Vector3, float>)&Flow_CalculateDistance);
    }
}
```

The generator needs the class to be `partial` and inside a namespace. [Source Generators](./ceres_codegen.md) lists all generators in Ceres.
