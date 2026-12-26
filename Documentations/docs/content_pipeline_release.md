# Releases and Storage

An [asset bundle build](./content_pipeline_bundles.md) keeps its bundles in immutable build folders. A release is a small index that lists which bundles a version needs and where they are.

[Content directories](./content_pipeline_directory.md) do not use releases. Deploy their archives and version files directly.

## Create a release

```csharp
string platformRoot = Path.Combine("Export/Content", "development", request.Target.ToString());

DynamicContentReleaseResult release = new DynamicContentReleaseBuilder().Build(
    new DynamicContentReleaseRequest
    {
        ArtifactManifestPath = result.ManifestPath,
        StorageRoot = platformRoot,
        OutputRoot = Path.Combine(platformRoot, "output"),
        DynamicLoadPath = ResourceSystem.DynamicLoadPath
    });
```

For an update, also pass the release of the baseline and the previous release:

```csharp
DynamicContentReleaseResult updateRelease = new DynamicContentReleaseBuilder().Build(
    new DynamicContentReleaseRequest
    {
        ArtifactManifestPath = update.ManifestPath,
        StorageRoot = platformRoot,
        OutputRoot = Path.Combine(platformRoot, "output"),
        DynamicLoadPath = ResourceSystem.DynamicLoadPath,
        BaselineReleaseManifestPath = baselineRelease.ManifestPath,
        PreviousReleaseManifestPath = previousRelease.ManifestPath
    });
```

```text
<OutputRoot>/baselines|updates/<build-id>/
  release-manifest.json
  catalog.bin or catalog.json
  catalog.hash
```

## Deploy a release

A release contains no bundles, so it cannot be loaded as it is. Choose one of these:

| Goal | Use |
| --- | --- |
| Upload or install with your own tools | Read `bundleSources` in `release-manifest.json` and copy the listed bundles next to the catalog |
| Get one complete folder to ship or zip | `DynamicContentPackageMaterializer.Materialize` |
| Try the release in the Editor without copying bundles | `DynamicContentCatalogProjection.Create` |

Load the deployed folder with [`ResourceSystem.LoadCatalogAsync`](./core_resource.md#load-external-catalogs).

## Clean up old builds

Every baseline and update stays on disk until you remove it. Preview what would be deleted, then run the cleanup:

```csharp
ContentBuildStorageCleanupPreview preview = ContentBuildStorageMaintenance.Preview(
    "Export/Content", "development", EditorUserBuildSettings.activeBuildTarget);

Debug.Log($"{preview.CandidateDirectories.Length} folders, {preview.CandidateBytes} bytes");

ContentBuildStorageCleanupResult cleanup = ContentBuildStorageMaintenance.Execute(
    "Export/Content", "development", EditorUserBuildSettings.activeBuildTarget);
```

Cleanup keeps the current baseline and its latest update. To keep more, pass the `artifact-manifest.json` paths of every build that a live release or a rollback still needs. Files that could not be deleted are listed in `cleanup.Failures`.

Cleanup covers asset bundle and content directory builds. A content directory is removed when no kept version uses it.

Related API: <xref:Ceres.ContentPipeline.ContentBuildStorageMaintenance>.
