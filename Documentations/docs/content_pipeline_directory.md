# Content Directories

A content directory is Unity's archive-based alternative to asset bundles. It needs Unity 6.6 or later, Addressables 4.2 and binary catalogs.

You build it from the same [build graph](./content_pipeline_graph.md), and addresses, labels, sub-assets and scenes load as they do from asset bundles.

## Build content with updates

Use `ContentDirectoryBuildBackend` with the same request as an [asset bundle build](./content_pipeline_bundles.md):

```csharp
IContentBuildBackend backend = new ContentDirectoryBuildBackend();
ContentPipelineBuildResult result = backend.Build(request);
```

Baselines and updates work the same way, with these differences:

- `TargetArchiveSizeBytes` limits how much content goes into one archive. `Packing`, `RemoteLoadPath` and `DevelopmentBuild` are ignored.
- `Target` must be the active build target.
- Every explicit asset must be Remote.
- Sprite atlases cannot be explicit assets.
- `AssetBuildDependencyHashes` only makes shaders build again.
- Use a different channel from asset bundle builds. The two kinds of builds cannot be mixed.

```text
<OutputRoot>/<channel>/<BuildTarget>/
  directories/<directory-id>/   content0.archive, content1.archive, ...
  baselines/<build-id>/         content-version.json, catalog.bin
  updates/<build-id>/           content-version.json, catalog.bin
```

A baseline and its updates share one directory. An update only adds archives with new files, so players download the new archives together with the new `content-version.json` and `catalog.bin`.

### Install the archives elsewhere

`content-version.json` finds the archives through its `directory` field, which is relative to the file. Change that field when you install the archives in another folder, and leave the rest of the file as it is.

## Build a standalone package

`ContentDirectoryPackage` builds content that is installed on its own, such as a mod, into one folder that you can move or zip:

```csharp
ContentDirectoryPackage.Build("author/package-name", graph, outputPath);
```

```text
<outputPath>/
  content-version.json
  catalog.bin
  content/                      content0.archive, content1.archive, ...
```

Give every package that is loaded together a different ID. The optional `targetArchiveSizeBytes` sets the uncompressed content size per archive. Building again replaces the generated files and keeps unrelated files in the folder.

## Load a content directory

Pass the folder that contains `content-version.json`:

```csharp
bool loaded = await ResourceSystem.LoadCatalogAsync(versionFolder);
```

- Load packages before your main content. The directory loaded last supplies the assets that several directories share.
- When a package and the main catalog use one address for different assets, loading that address returns the asset of the main catalog. Loading by label still returns the matches of all catalogs.
- A version cannot be switched after it is loaded.
- The folder with the archives must be writable when you switch versions.
- Unity keeps the archives open while a version is loaded. Leave Play Mode before you [clean up old builds](./content_pipeline_release.md#clean-up-old-builds).
