# Resource Loading

`ResourceSystem` loads assets by Addressables address. It returns handles that work with UniTask, and it can also load content that is delivered outside the Player.

| Type | Purpose |
| --- | --- |
| `ResourceSystem` | Loads, instantiates and releases assets, and loads external catalogs |
| `ResourceHandle<T>` | Tracks one load. Await it to get the asset and release it when you are done |
| `SoftAssetReference<T>` | An Inspector field that stores an address instead of a direct reference |

## Load assets

Load by Addressables address and release the returned handle when the asset is no
longer needed.

```csharp
using Ceres.Resource;
using Cysharp.Threading.Tasks;
using UnityEngine;

public sealed class IconLoader : MonoBehaviour
{
    private ResourceHandle<Texture2D> _iconHandle;

    public async UniTask LoadIconAsync()
    {
        _iconHandle = ResourceSystem.LoadAssetAsync<Texture2D>("UI/Icons/Main");
        Texture2D icon = await _iconHandle;

        // Use icon here.
    }

    private void OnDestroy()
    {
        ResourceSystem.Release(_iconHandle);
    }
}
```

`ResourceHandle<T>` can be awaited directly, converted to UniTask, or observed
with a callback.

```csharp
ResourceHandle<AudioClip> handle = ResourceSystem.LoadAssetAsync<AudioClip>("Audio/Open");

handle.RegisterCallback(clip =>
{
    Debug.Log($"Loaded clip: {clip.name}");
});

AudioClip result = await handle.ToUniTask();
ResourceSystem.Release(handle);
```

Use `LoadAssetsAsync` when loading all assets under one key or a merged set of
keys. The merge mode follows Addressables semantics.

```csharp
string[] labels = { "Character", "Common" };

ResourceHandle<IList<GameObject>> handle =
    ResourceSystem.LoadAssetsAsync<GameObject>(
        labels,
        ResourceSystem.MergeMode.Union);

IList<GameObject> prefabs = await handle;
ResourceSystem.Release(handle);
```

Use `InstantiateAsync` for prefab instances. Release either through the original
handle while it is still valid or through the created instance.

```csharp
ResourceHandle<GameObject> handle =
    ResourceSystem.InstantiateAsync("Actors/Npc01", transform);

GameObject instance = await handle;

// Later, when the instance is no longer needed.
ResourceSystem.ReleaseInstance(instance);
```

Use `EnsureAssetExists` when you want an explicit failure before starting a load.
It throws `InvalidResourceRequestException` when Addressables cannot resolve the
requested location.

```csharp
try
{
    await ResourceSystem.EnsureAssetExistsAsync<GameObject>("Actors/Npc01");
}
catch (InvalidResourceRequestException exception)
{
    Debug.LogError(exception.Message);
}
```

## Handle lifetime

`ResourceHandle` and `ResourceHandle<T>` are value types. A default handle or a
released handle is invalid, so calling `ResourceSystem.Release` on an invalid
handle is safe.

```csharp
ResourceHandle<Material> handle = ResourceSystem.LoadAssetAsync<Material>("Materials/Shared");
Material material = await handle;

if (handle.IsValid())
{
    ResourceSystem.Release(handle);
}
```

The handle also implements `IDisposable`, so short-lived loads can use `using`.
Only use this pattern when the loaded asset does not need to stay referenced
after the scope ends.

```csharp
using ResourceHandle<TextAsset> handle =
    ResourceSystem.LoadAssetAsync<TextAsset>("Configs/Startup");

TextAsset text = await handle;
```

## SoftAssetReference

`SoftAssetReference<T>` is a serializable field that stores the address of an
asset. The asset is not loaded with the object that references it. In the Editor
the field also stores a GUID, so you can assign it like an ordinary object field.

```csharp
using Ceres.Resource;
using Cysharp.Threading.Tasks;
using UnityEngine;

public sealed class CharacterPortrait : MonoBehaviour
{
    [SerializeField]
    private SoftAssetReference<Texture2D> portrait;

    private ResourceHandle<Texture2D> _portraitHandle;

    public async UniTask<Texture2D> LoadPortraitAsync()
    {
        _portraitHandle = portrait.LoadAsync();
        return await _portraitHandle;
    }

    private void OnDestroy()
    {
        ResourceSystem.Release(_portraitHandle);
    }
}
```

`SoftAssetReference.LoadAsync()` caches the first valid handle so repeated calls
do not start duplicate requests. After the returned handle is released, the
cached handle becomes invalid and the next `LoadAsync()` call can load again.

In the Inspector, dragging an asset that is not addressable yet into a `SoftAssetReference` field
will add it to Addressables. If no custom address formatter is configured, the
asset path is used as the address.

![SoftAssetReference Inspector](../resources/images/soft_asset_reference.png)

Use `AssetReferenceConstraintAttribute` to restrict the object field, choose a
target Addressables group, customize the generated address, or force an existing
entry into the configured group.

```csharp
using Ceres.Resource;
using UnityEngine;
using UObject = UnityEngine.Object;

public sealed class CharacterDefinition : ScriptableObject
{
    [AssetReferenceConstraint(
        typeof(Texture2D),
        formatter: nameof(FormatPortraitAddress),
        group: "Characters",
        forceGroup: true)]
    [SerializeField]
    private SoftAssetReference<Texture2D> portrait;

    private string FormatPortraitAddress(UObject asset)
    {
        return $"Characters/Portraits/{asset.name}";
    }
}
```

## Load external catalogs

`ResourceSystem.LoadCatalogAsync` adds the content of a folder outside the Player, such as DLC or a mod. Its assets can then be loaded by address like any other. `LoadCatalog` is the synchronous version.

```csharp
using Ceres.Resource;
using Cysharp.Threading.Tasks;
using UnityEngine;

public sealed class RemoteContentBootstrap : MonoBehaviour
{
    private ResourceHandle<GameObject> _heroHandle;

    public async UniTask MountAsync(string packageDirectory)
    {
        bool loaded = await ResourceSystem.LoadCatalogAsync(packageDirectory);
        if (!loaded)
        {
            Debug.LogError($"Failed to load content: {packageDirectory}");
            return;
        }

        _heroHandle = ResourceSystem.LoadAssetAsync<GameObject>("Characters/Hero");
        GameObject prefab = await _heroHandle;

        // Use prefab here.
    }

    private void OnDestroy()
    {
        ResourceSystem.Release(_heroHandle);
    }
}
```

What the folder must contain depends on how the content was built:

| Content | Files |
| --- | --- |
| Asset bundles | `catalog.bin` or `catalog.json`, the matching `catalog.hash` and every bundle, all in one folder |
| [Content directory](./content_pipeline_directory.md#load-a-content-directory) | `content-version.json`, `catalog.bin` and the archives |

- Extract zipped packages first.
- Keep asset bundle folders writable, because loading a catalog updates the bundle paths stored in it.
- `LoadCatalogAsync` returns `false` and logs an error when the catalog is missing or cannot be loaded. Do not load assets of the package in that case.

## Create the content

- [Exporting Groups](./resource_export.md) exports selected Addressables groups.
- [Content Pipeline](./core_content_pipeline.md) builds content that your project describes in code, with shared dependencies and updates.
- [Mods](./gameplay_mod.md) exports mod packages from an Editor window.

Related API: <xref:Ceres.Resource.ResourceSystem>.
