# Content Pipeline

Content Pipeline builds downloadable content, DLC and other packages from a graph that your project describes in code. It runs in the Editor, uses Addressables to produce the output, and does not need persistent Addressable groups.

![Content Pipeline architecture](../resources/images/content-pipeline-architecture.svg)

## When to use it

| Situation | Use |
| --- | --- |
| Your content is defined by your own assets or data, such as DLC definitions or character packs | Content Pipeline |
| Several packages share dependencies that should be built once | Content Pipeline |
| Players download incremental updates | Content Pipeline |
| You already keep content in Addressable groups and only want to export some of them | [Exporting Groups](./resource_export.md) |
| You are building a mod | [Mods](./gameplay_mod.md) |

## Requirements

| Output | Unity | Addressables |
| --- | --- | --- |
| Asset bundles | 2022.3 or later | `2.9.x` or `4.2.x` |
| Content directory | 6.6 or later | `4.2.x` with binary catalogs |

Other Addressables versions are rejected before the build starts. Select a supported version in Package Manager, because the version that Ceres installs by default can be older.

When you move from Addressables `2.9.x` to `4.2.x`, create a new baseline and deploy its catalog and bundles together. Addressables `4.2.x` cannot load the older binary catalogs.

The API is in the Editor-only assembly `Ceres.ContentPipeline.Editor`, namespace `Ceres.ContentPipeline`.

## How a build works

1. [Describe the content](./content_pipeline_graph.md) as scopes and assets. Ceres finds the dependencies and reports problems.
2. Build a baseline, then incremental updates, with one of two backends:
   - [Asset bundles](./content_pipeline_bundles.md) for all supported Unity versions.
   - [Content directories](./content_pipeline_directory.md) for Unity 6.6 or later.
3. For asset bundles, [create a release](./content_pipeline_release.md) that lists the files to deploy.
4. Load the result at runtime with [`ResourceSystem.LoadCatalogAsync`](./core_resource.md#load-external-catalogs).

Your project supplies the content definitions, the build UI and the deployment.

## Minimal example

This Editor script builds one prefab as a baseline:

```csharp
using Ceres.ContentPipeline;
using Ceres.Resource;
using UnityEditor;
using UnityEngine;

public sealed class HeroContent : IContentBuildGraphContributor
{
    public string Id => "my-game.hero";

    public void Contribute(ContentBuildGraphContributionContext context)
    {
        const string path = "Assets/Content/Characters/Hero.prefab";

        context.AddScope(new ContentScopeDefinition(
            "characters.hero", "Hero", version: "1", defaultLocation: ContentLocation.Remote));
        context.AddAsset(new ContentAssetContribution(
            scopeId: "characters.hero",
            assetId: AssetDatabase.AssetPathToGUID(path),
            assetPath: path,
            address: "Characters/Hero",
            locationHint: ContentLocation.Remote));
    }

    [MenuItem("My Game/Build Content")]
    private static void Build()
    {
        ContentBuildGraph graph = new ContentBuildGraphBuilder().Build(
            new IContentBuildGraphContributor[] { new HeroContent() },
            new UnityContentAssetDependencyResolver());

        ContentPipelineBuildResult result = new AddressablesContentBuildBackend().Build(
            new ContentPipelineBuildRequest
            {
                Graph = graph,
                OutputRoot = "Export/Content",
                RemoteLoadPath = ResourceSystem.DynamicLoadPath
            });

        if (!result.Succeeded) throw result.Exception;
        Debug.Log($"Manifest: {result.ManifestPath}");
    }
}
```

`Build` stores exceptions in the result and does not throw them, so always check `Succeeded`.

## Creating a content release

An asset bundle build is kept as an immutable record, not as a folder you can ship. [Releases and Storage](./content_pipeline_release.md) shows how to create a release from it and how to clean up old builds.

## Build safely

Do not run a content build at the same time as a Player build or another Addressables build in the same Editor. Keep generated assets on disk until the build and any packaging step that uses their paths have finished.

On Windows, pass ordinary absolute paths and do not add long-path prefixes. Ceres handles long paths in its own file operations. Limits of Unity and other build tools still apply.

Related API: <xref:Ceres.ContentPipeline.ContentBuildGraphBuilder> and
<xref:Ceres.ContentPipeline.AddressablesContentBuildBackend>.
