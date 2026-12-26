# Build Graph

A build graph lists the content to build: scopes, the assets in them, and every dependency those assets need. You add scopes and assets, and Ceres finds the dependencies.

## Contribute content

Implement `IContentBuildGraphContributor` to translate your project's content definitions into scopes and assets:

```csharp
using Ceres.ContentPipeline;
using UnityEditor;
using UnityEngine;

public sealed class CharacterContentContributor : IContentBuildGraphContributor
{
    private const string ScopeId = "characters.base";

    public string Id => "my-game.characters";

    public void Contribute(ContentBuildGraphContributionContext context)
    {
        context.AddScope(new ContentScopeDefinition(
            ScopeId,
            "Base Characters",
            version: "3",
            defaultLocation: ContentLocation.Remote));

        const string prefabPath = "Assets/Content/Characters/Hero.prefab";

        context.AddAsset(new ContentAssetContribution(
            scopeId: ScopeId,
            assetId: AssetDatabase.AssetPathToGUID(prefabPath),
            assetPath: prefabPath,
            address: "Characters/Hero",
            labels: new[] { "Character", "Playable" },
            typeName: typeof(GameObject).AssemblyQualifiedName,
            locationHint: ContentLocation.Remote,
            ownershipHint: ContentOwnership.Scope,
            packingHint: "character-prefabs"));
    }
}
```

Then build the graph:

```csharp
ContentBuildGraph graph = new ContentBuildGraphBuilder().Build(
    new IContentBuildGraphContributor[] { new CharacterContentContributor() },
    new UnityContentAssetDependencyResolver());
```

Every ID, address, label and packing hint must be the same on each build. Do not derive them from enumeration order or object instance IDs.

If a contributor throws, the builder throws `ContentBuildGraphContributorException` with the contributor ID and the original exception.

### Scopes

A scope is a unit of content with its own identity and version, such as one DLC or character pack. Use a stable ID, for example a source asset GUID or a package ID. `Properties` can hold extra project metadata.

Changing the metadata of a scope marks it as changed for the next update. `Enabled` is recorded the same way but does not filter anything, so leave disabled content out of the graph yourself.

### Assets

Use the GUID of the main asset as `assetId`. Sub-assets cannot be added on their own. Save them as separate assets first.

You only add the assets you want to load by address or label. Their dependencies are included automatically.

## Location

`ContentLocation` says where an asset is delivered:

| Value | Meaning |
| --- | --- |
| `Local` | Ships with the Player and does not change until the next baseline |
| `Remote` | Delivered separately and can be updated |
| `Unspecified` | No decision. Avoid it for production content |

A dependency used by both Local and Remote assets is placed in Local content, so Remote bundles use the copy in the Player.

## Ownership

`ContentOwnership` says which part of the build contains an asset:

| Value | Meaning |
| --- | --- |
| `Scope` | One scope owns it |
| `Shared` | Several scopes use it and it is built once |
| `BuiltIn` | Unity or the Player supplies it |
| `Metadata` | Generated or descriptive content |
| `Excluded` | Listed for analysis but not built |
| `Unspecified` | Ceres decides |

An asset used by several scopes becomes `Shared` automatically.

![Shared dependency ownership and location planning](../resources/images/content-pipeline-shared-dependencies.svg)

## Check the graph

Check `IsBuildable` before every build. It is `false` when the graph has an error, such as a duplicate address, a missing asset or conflicting hints.

```csharp
if (!graph.IsBuildable)
{
    foreach (ContentBuildDiagnostic diagnostic in graph.Diagnostics)
    {
        Debug.LogError(
            $"{diagnostic.Code}: {diagnostic.Message} " +
            $"(scope: {diagnostic.ScopeId}, asset: {diagnostic.AssetId})");
    }

    return;
}
```

`Scopes`, `Assets` and `Edges` list the contents of the graph. These methods answer common questions:

| Method | Returns |
| --- | --- |
| `GetForwardDependencyClosure(scopeId)` | Everything the scope needs |
| `GetReverseImpactClosure(scopeId)` | Every asset that depends on the assets of the scope |
| `GetImpactedScopes(scopeId)` | Every scope affected when the scope changes |
| `GetDirectDependencies(assetId)` | Direct dependencies of one asset |

`ContentBuildGraphReport.ToJson` writes a stable report that you can keep in build logs or compare between builds:

```csharp
File.WriteAllText("Library/ContentGraph.json", ContentBuildGraphReport.ToJson(graph, prettyPrint: true));
```

## Use the graph in Play Mode

`ContentBuildGraphAssetDatabaseMount` lets Addressables load the assets of a graph straight from the project, so you can test content without building it.

```csharp
await Addressables.InitializeAsync().Task;

ContentBuildGraphAssetDatabaseMount mount =
    ContentBuildGraphAssetDatabaseMount.Create(graph, "MyGame.Content");

Debug.Log($"Mounted {mount.LocationCount} assets.");
```

Load the assets by address, asset ID or label. Labels can overlap with other catalogs. An address or asset ID that already points to a different asset is rejected. Assets owned as `BuiltIn` or `Excluded` are not mounted because the build does not contain them either.

Call `mount.Dispose()` when Play Mode ends, before an assembly reload and when the Editor quits. Do not mount a graph while the built catalog of the same content is loaded.

Related API: <xref:Ceres.ContentPipeline.ContentBuildGraph>,
<xref:Ceres.ContentPipeline.IContentBuildGraphContributor> and
<xref:Ceres.ContentPipeline.ContentBuildGraphAssetDatabaseMount>.
