# Source Generators

Ceres writes repetitive code for you when your project compiles. Mark a type as shown below, and the generated members become available.

| You write | Ceres generates | Guide |
| --- | --- | --- |
| A `partial` class derived from `ExecutableFunctionLibrary` | Registration of its functions for Flow | [Function Libraries](./flow_function_library.md) |
| A class with `[ExecutableEvent]` | Flow nodes for the event | [Executable Events](./flow_executable_event.md#custom-event) |
| A `partial` class with `[GenerateFlow]` | The code that lets the class own a Flow graph | [Graph Containers](./flow_runtime_architecture.md#use-your-own-base-class) |
| A `partial` event class | A `Create` method that fills the event | [Events](./core_events.md) |
| A Data Table row class | Fast reading and writing of its rows | [Data Tables](./core_data_driven.md) |
| A UI Toolkit view with element attributes | Queries for its elements | [UI Toolkit Preview](./ui_toolkit_preview.md) |

Put the first three inside a namespace. They do not work for classes in the global namespace.

Flow can also turn whole graphs into C#. See [Generated C# Runtime](./flow_codegen.md#generated-c-runtime).

## Rebuild the generators

You only need this when you change the generators themselves. Install the .NET SDK and run this command in `Packages/com.kurisu.ceres/Runtime/SourceGenerators/Source~`:

```text
dotnet publish -c Release
```
