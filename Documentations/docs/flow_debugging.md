# Debugging

Step through a graph in Play Mode, look at port values, and apply graph changes without leaving Play Mode.

## Debug mode

Click `Enable Debug Mode` in the upper-right toolbar. Use `Next Frame` to advance node by node.

## Breakpoints

Right-click an executable node and select `Add breakpoint`, then use `Next Breakpoint` in the toolbar.

![Debug](../resources/images/flow_debugger.png)

## Port values

While the graph is paused, move the mouse over an input port of the current node to see its value.

![Port Debug](../resources/images/port_debug.png)

## Hot reload

Turn on `Hot Reload` in the Flow editor toolbar, then save the graph in Play Mode. The next event uses the new graph. Logic that is already running may finish with the old one.

Hot reload works for graphs that belong to components.

![Hot Reload](../resources/images/hot_reload.png)

## Related guides

- [Graph Tracker](./flow_graph_tracker.md) for logging and measuring nodes from code
- [Events](./core_events.md#event-debugger) for tracing Ceres events
