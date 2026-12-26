# Flow Concepts

Flow is a visual scripting system that runs on your C# code. A graph starts from an event, calls functions through nodes, and belongs to a Unity object.

## Events

An event starts a chain of nodes and can pass values to it.

![Flow events](../resources/images/flow_events.png)

You can create events in the graph or expose them from C#. See [Executable Events](./flow_executable_event.md).

## Functions

A function node calls a C# method. Its ports match the parameters and the return type of the method. Expose your own methods with:

- [Executable Functions](./flow_executable_function.md) for methods of an object.
- [Function Libraries](./flow_function_library.md) for static methods.
- [Graph Functions](./flow_graph_function.md) for logic that you build as a graph.

Ceres also includes [built-in nodes](./flow_builtin_nodes.md) for control flow, math and common Unity APIs.

## Containers

Every graph belongs to a container, such as a component or a ScriptableObject. The container stores the graph, and graph nodes can call its methods. [Graph Containers](./flow_runtime_architecture.md) helps you choose one.

## Execution order

Nodes run in two ways:

- **Forward:** nodes connected by execution ports run one after another.
- **Dependency:** when a node needs an input value, the node that supplies the value runs first.

![Forward and dependency execution](../resources/images/ceres_concept_execution_path.png)

Here `Log String` needs the `message` value. `Get message` has no execution connection, so it is evaluated just before `Log String`.

## Next steps

- [Quick Start](./flow_startup.md) builds a first graph.
- [Debugging](./flow_debugging.md) shows how to step through a running graph.
- [Code Generation](./flow_codegen.md) turns a finished graph into C#.
