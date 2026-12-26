# Exporting Groups

`ResourceExporter` exports selected Addressables groups as a package that players can load outside the Player build. Use it when your content is already organized in groups. For content that is defined in code, shares dependencies or needs updates, use the [Content Pipeline](./core_content_pipeline.md).

The exporter is an Editor API in the `Ceres.Resource.Editor` namespace. You call it from your own menu item or build script.

## Export asset bundles

Describe the package with a `ResourceExportContext` and list the build steps:

```csharp
using Ceres.Resource.Editor;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;

public static class CharacterExport
{
    [MenuItem("My Game/Export Characters")]
    private static void Export()
    {
        var context = new ResourceExportContext
        {
            Name = "Characters",
            AssetGroupFilter = IsCharacterGroup
        };

        ResourceExporter.CreateFromContext(context, new IResourceBuilder[]
        {
            new AddressableAssetBuilder(),
            new DefaultBundleNamePatchBuilder()
        }).Export();
    }

    private static bool IsCharacterGroup(AddressableAssetGroup group)
    {
        return group && group.Name.StartsWith("Characters");
    }
}
```

| Setting | Meaning |
| --- | --- |
| `Name` | Name of the package and its output folder |
| `Id` | Identifies the package at runtime. It defaults to `Name` and must be different for packages that are loaded together |
| `AssetGroupFilter` | Selects the groups. Without a filter, each group's **Include in Build** setting decides |

`DefaultBundleNamePatchBuilder` gives the built-in shader and script bundles a package-specific name. Add it when you export from the same project as the Player, so these bundles do not collide.

`AddressableAssetBuilder` restores your group settings after the export. `DefaultBundleNamePatchBuilder` sets the bundle naming options back to **Project Name**, so set them again if your project uses a different value.

## Export a content directory

With Unity 6.6 or later, Addressables 4.2 and binary catalogs, you can export a [content directory](./content_pipeline_directory.md) instead. Set `UseContentDirectory` and leave out `AddressableAssetBuilder` and `DefaultBundleNamePatchBuilder`:

```csharp
var options = new ResourceExportOptions { UseContentDirectory = true };

ResourceExporter.CreateFromContext(context, new IResourceBuilder[0], options).Export();
```

`ResourceExporter.SupportsContentDirectory` tells you whether the project meets the requirements.

## Output

The package is built in `Export/<BuildTarget>/<Name>` and packed into a zip file. `ResourceExportOptions` changes this:

| Option | Default | Meaning |
| --- | --- | --- |
| `OutputRoot` | `Export/<BuildTarget>` | Where to write the package |
| `ZipOutput` | `true` | Create a zip file |
| `DeleteBuildDirectoryAfterZip` | `true` | Keep only the zip file |

`Export` returns whether the export succeeded. Use `ExportWithResult` to get the error and the output paths.

## Add your own files

Derive from `CustomBuilder` to add a build step. This one writes a license file into the package:

```csharp
using System.IO;
using Ceres.Resource.Editor;

public sealed class LicenseBuilder : CustomBuilder
{
    public override string Description => "Write package license metadata.";

    public override void Build(ResourceExportContext context)
    {
        File.WriteAllText(
            Path.Combine(context.BuildPath, "LICENSE.txt"),
            "Your license text");
    }
}
```

Builders run in the listed order. `Cleanup` runs in reverse order, also when a build step fails.

## Load the package

The exporter does not install the package. Extract it on the player's device and pass its folder to [`ResourceSystem.LoadCatalogAsync`](./core_resource.md#load-external-catalogs).

Related API: <xref:Ceres.Resource.Editor.ResourceExporter>.
