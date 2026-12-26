# Asset Bundle Builds

`AddressablesContentBuildBackend` builds a [build graph](./content_pipeline_graph.md) as asset bundles with an Addressables catalog. It works in memory and does not change your project's Addressables settings or groups.

Start with a baseline. After that, build updates that contain only what changed.

## Build a baseline

```csharp
var request = new ContentPipelineBuildRequest
{
    Graph = graph,
    OutputRoot = "Export/Content",
    Channel = "development",
    PlayerVersion = "1.0.0",
    RemoteLoadPath = ResourceSystem.DynamicLoadPath,
    Target = EditorUserBuildSettings.activeBuildTarget,
    BuildKind = ContentPipelineBuildKind.Baseline,
    Packing = new ContentBundlePackingOptions
    {
        Mode = ContentBundlePackingMode.SizeOptimized,
        TargetBundleSizeBytes = 128L * 1024L * 1024L
    }
};

ContentPipelineBuildResult result = new AddressablesContentBuildBackend().Build(request);

if (!result.Succeeded)
{
    throw result.Exception;
}
```

`Build` does not throw build errors. Check `Succeeded` and read `Exception`.

`Channel` separates builds that must not mix, such as `development` and `release`. It can contain lowercase letters, digits and single hyphens.

## Build an update

An update compares the graph with the previous build and rebuilds the changed Remote scopes and everything that uses a changed shared asset.

```csharp
string baselineManifest = ContentBuildStore.GetCurrentBaselineManifestPath(
    "Export/Content", "development", EditorUserBuildSettings.activeBuildTarget);

// The latest update, or the baseline when there is no update yet.
string previousManifest = ContentBuildStore.GetCurrentContentManifestPath(
    "Export/Content", "development", EditorUserBuildSettings.activeBuildTarget);

request.Graph = currentGraph;
request.BuildKind = ContentPipelineBuildKind.Update;
request.BaselineManifestPath = baselineManifest;
request.PreviousManifestPath = previousManifest;

ContentPipelineBuildResult update = new AddressablesContentBuildBackend().Build(request);
```

- Pass the complete current graph. Do not leave out unchanged scopes.
- Keep the Unity, Addressables and Scriptable Build Pipeline versions, platform, channel, load path and packing options of the baseline. Otherwise the build fails.
- A change to Local content needs a new baseline.
- When nothing changed, the result has `UpToDate` set and no build runs.

![Baseline and update lifecycle](../resources/images/content-pipeline-update-lifecycle.svg)

## Choose a packing mode

| Mode | Bundles |
| --- | --- |
| `LogicalPartitions` | One group per scope and `packingHint`. Shared assets are grouped by kind, such as textures or materials |
| `SizeOptimized` | Assets of the same kind are grouped until they reach `TargetBundleSizeBytes` |

Both modes keep Local and Remote content apart. A single large asset can still exceed the target size because it is never split.

Updates keep the bundle layout of the baseline, so a small change does not move other assets. Build a new baseline when you want to rebalance bundles. Changing packing hints also changes the layout.

## Include extra build inputs

Some results depend on settings that Unity does not track per asset, such as your own shader compilation policy. Pass a digest for each affected asset in `AssetBuildDependencyHashes`, keyed by asset ID:

```csharp
request.AssetBuildDependencyHashes = new Dictionary<string, string>
{
    [assetGuid] = compilationPolicyHash
};
```

A changed digest rebuilds the asset. Pass the complete dictionary to both baseline and update builds. Adding the first entry or removing the last one needs a new baseline. Unknown asset IDs and empty digests make the build fail.

## Output

```text
<OutputRoot>/<channel>/<BuildTarget>/
  current-baseline.json
  latest-update-candidate.json
  baselines/<build-id>/
    artifact-manifest.json
    remote/
    local/
    metadata/
  updates/<build-id>/
    artifact-manifest.json
    remote/
    metadata/
```

Do not edit these folders. Find builds through `ContentBuildStore` and the result instead of checking whether a folder exists.

Next, [create a release](./content_pipeline_release.md) to deploy the build.

Related API: <xref:Ceres.ContentPipeline.AddressablesContentBuildBackend>,
<xref:Ceres.ContentPipeline.ContentPipelineBuildRequest> and
<xref:Ceres.ContentPipeline.ContentBundlePackingOptions>.
