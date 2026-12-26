# Mods

The Mod module exports content as mod packages and loads installed mods when the game starts. A package contains a catalog, its content and a `ModConfig.cfg` file with the name, version and author.

![Mod authoring and runtime lifecycle](../resources/images/gameplay-mod-lifecycle.svg)

Projects with Unity 6.6 or later, Addressables 4.2 and binary catalogs export mods as [content directories](./content_pipeline_directory.md). Other projects export asset bundles.

## Export a mod

1. Create **Ceres > Mod > Export Config** in the Project window and fill it in:

    | Field | Purpose |
    | --- | --- |
    | `modName` | Name of the package |
    | `version` | Version of the mod |
    | `authorName` | Author of the mod |
    | `description` and `iconData` | Optional information to show in a mod list |
    | `customBuilders` | Extra [build steps](./resource_export.md#add-your-own-files) |

2. Open **Tools > Ceres > Mod > Mod Exporter** and select the configuration.
3. Put the assets of the mod in an Addressables group whose name starts with `Mod_<modName>`. **Create Addressable Group** creates one for asset bundles.
4. Choose **Export Mod**. The zip file is written to `Export/<BuildTarget>`.

Choose a `modName` that stays unique after spaces are removed, because the zip file and its root folder use it. Two mods with the same name conflict even when their authors differ.

The export configuration is also a Flow graph. Implement `Flow_OnBuild` to run logic before the content is built, and `Flow_OnCleanup` to run logic afterwards.

### Content directory mods

- All groups that match the name prefix are exported as they are.
- Load one sprite of a texture with the address `address[spriteName]`.
- Sprite atlases cannot be entries. Add the sprites instead.

### Asset bundle mods

When you export mods from the same project as the Player, add `DefaultBundleNamePatchBuilder` to `customBuilders`, so built-in shader and script bundles do not collide with those of the Player.

## Load mods

Initialize the module once, before you load your main content:

```csharp
using Ceres.Gameplay.Mod;

await ModAPI.Initialize(ModConfig.Get());
```

This looks for mods in `ModConfig.LoadingPath`:

| Platform | Default path |
| --- | --- |
| Editor and desktop | `Mods` next to the application |
| Android | `Application.persistentDataPath/Mods` |

Every zip file found there is extracted and then deleted. Each enabled mod is loaded, and its assets are available by address.

If the mods and your main content are content directories and use the same address, the main content is used. Asset bundle mods can be used together with content directories. Mods whose catalogs were built with Addressables 3 or earlier must be exported again for Addressables 4.

`ModAPI.GetAllInfos()` returns the installed mods, including disabled ones. `ModAPI.Refresh` tells you when the list changes.

## Enable, disable and delete mods

Changes take effect the next time the game starts. Save the config to keep them:

```csharp
ModAPI.EnabledMod(modInfo, isEnabled: false);
ModConfig.Get().Save();
```

```csharp
ModAPI.DeleteMod(modInfo);
ModConfig.Get().Save();
```

A deleted mod is removed from disk at the next start. Do not call `DeleteModFromDisk` while assets of the mod are still loaded.

The state belongs to one combination of name, version and API version. A new version of a mod starts enabled again.

## Check the API version

`ModConfig.ApiVersion` is written into each mod. `ModLoader.LoadModAsync` loads a single mod only when its version equals the configured one.

`ModAPI.Initialize` does **not** make this check with the default loader. To reject incompatible mods at startup, pass your own `IModLoader` that validates each mod before it calls `ResourceSystem.LoadCatalogAsync`:

```csharp
await ModAPI.Initialize(ModConfig.Get(), projectModLoader);
```

Ceres does not check signatures, trust or dependencies between mods.

Related API: <xref:Ceres.Gameplay.Mod.ModAPI>,
<xref:Ceres.Gameplay.Mod.ModLoader>, <xref:Ceres.Gameplay.Mod.ModConfig> and
<xref:Ceres.Gameplay.Mod.Editor.ModExportConfig>.
