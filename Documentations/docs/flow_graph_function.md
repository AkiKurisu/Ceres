# Graph Functions

A graph function is reusable logic that you build as a graph instead of C#.

| Kind | Available in |
| --- | --- |
| [Local function](#local-functions) | The graph that contains it |
| [Flow Graph Function asset](#shared-functions) | Every graph |

## Local functions

1. Click **+** on the blackboard and select **Function**. The function opens as a subgraph.
2. Set its inputs and output.

    ![Configure Input](../resources/images/flow_local_function_config.png)

3. Save the subgraph.
4. Return to the main graph and drag the function from the blackboard into it.

    ![Drag Function](../resources/images/flow_local_function_drag.png)

Rename a local function on the blackboard, like a variable.

## Shared functions

1. In the Project window, select **Create > Ceres > Flow Graph Function**.
2. Name the asset. Its name is also the name of the function.
3. Open the asset, set its inputs and output, build the logic and save it.
4. In the Inspector, set the **Runtime Type** to the type of [container](./flow_runtime_architecture.md) that calls the function.

    ![Set Flow Graph Function Runtime Type](../resources/images/flow_flow_graph_function_asset_inspector.png)

5. Open another graph and find the function by its name in the node search.

    ![Use Flow Graph Function](../resources/images/flow_flow_graph_function.png)

## Related guides

- [Executable Functions](./flow_executable_function.md) for functions written in C#
- [Function Libraries](./flow_function_library.md) for static C# functions
