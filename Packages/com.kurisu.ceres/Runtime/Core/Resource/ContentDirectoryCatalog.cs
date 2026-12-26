using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;
#if UNITY_6000_6_OR_NEWER && CERES_ADDRESSABLES_4_OR_NEWER && !ENABLE_JSON_CATALOG
using System.Collections.Generic;
using Unity.Loading;
using UnityEngine.AddressableAssets.Initialization;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.AddressableAssets.ResourceProviders;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.ResourceManagement.Util;
#endif

namespace Ceres.Resource
{
    internal static class ContentDirectoryCatalog
    {
        public static bool TryFindVersion(string path, out string versionPath)
        {
            var folder = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
            versionPath = Path.Combine(folder ?? string.Empty, ContentDirectoryVersion.FileName);
            return File.Exists(versionPath);
        }

#if UNITY_6000_6_OR_NEWER && CERES_ADDRESSABLES_4_OR_NEWER && !ENABLE_JSON_CATALOG
        private const string LocatorPrefix = "content-directory/";
        private const string PackagePrefix = LocatorPrefix + "package/";

        private static readonly Dictionary<string, (ContentDirectoryHandle Handle, string BuildId)> Mounts = new();

        public static void Load(string versionPath)
        {
            var handle = Addressables.InitializeAsync(false);
            handle.WaitForCompletion();
            Addressables.Release(handle);
            var version = ReadVersion(versionPath, out var catalogPath);
            Register(version, versionPath, catalogPath, File.ReadAllBytes(catalogPath));
        }

        public static async UniTask LoadAsync(string versionPath)
        {
            var handle = Addressables.InitializeAsync(false);
            await UniTask.WaitUntil(() => handle.IsDone);
            Addressables.Release(handle);
            var version = ReadVersion(versionPath, out var catalogPath);
            Register(version, versionPath, catalogPath, await File.ReadAllBytesAsync(catalogPath));
        }

        private static ContentDirectoryVersion ReadVersion(string versionPath, out string catalogPath)
        {
            var version = ContentDirectoryVersion.Load(versionPath);
            catalogPath = Path.Combine(Path.GetDirectoryName(versionPath)!, version.catalog);
            return version;
        }

        private static void Register(ContentDirectoryVersion version, string versionPath, string catalogPath, byte[] data)
        {
            using (var sha256 = SHA256.Create())
            {
                var hash = string.Concat(sha256.ComputeHash(data).Select(value => value.ToString("x2")));
                if (!string.Equals(hash, version.catalogSha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"The catalog does not belong to this content version: {catalogPath}");
            }

            var locatorId = (version.package ? PackagePrefix : LocatorPrefix) + version.buildId;
            var mounted = Mount(version, versionPath);
            if (Addressables.ResourceLocators.Any(locator => locator.LocatorId == locatorId)) return;

            var reader = new BinaryStorageBuffer.Reader(data, 1024, 1024,
                new BinaryContentCatalogData.Serializer().WithInternalIdResolvingDisabled());
            var catalog = reader.ReadObject<ContentCatalogData>(0, out _, false)
                ?? throw new InvalidDataException($"Cannot read the content catalog: {catalogPath}");
            if (catalog.BuildResultHash != mounted)
                throw new InvalidDataException($"The catalog does not match the mounted content: {catalogPath}");

            AddProvider<NativeContentAssetEntryProvider>();
            var locator = catalog.CreateCustomLocator(locatorId);

            // Unity prefers the last mount, but Addressables takes the first matching locator.
            var locators = Addressables.Instance.m_ResourceLocators;
            int firstPackage = version.package ? -1 : locators.FindIndex(info =>
                info.Locator.LocatorId.StartsWith(PackagePrefix, StringComparison.Ordinal));
            if (firstPackage < 0)
                Addressables.AddResourceLocator(locator);
            else
                locators.Insert(firstPackage, new ResourceLocatorInfo(locator, null, null));
        }

        // The directory mounted last supplies an asset that several directories contain, so the content of the Player is
        // mounted before the main content. Packages do not mount it, so they stay below it when they are loaded first.
        private static string Mount(ContentDirectoryVersion version, string versionPath)
        {
            var directory = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(versionPath)!, version.directory))
                .Replace('\\', '/');
            if (Mounts.TryGetValue(directory, out var mount) && mount.Handle.IsValid)
            {
                if (mount.BuildId != version.buildId)
                    throw new InvalidOperationException(
                        $"Another version of this content is already in use. Restart to change it: {directory}");
            }
            else
            {
                foreach (var archive in version.archives)
                {
                    var file = new FileInfo(Path.Combine(directory, archive.name));
                    if (!file.Exists || file.Length != archive.size)
                        throw new InvalidDataException($"Content archive is missing or incomplete: {file.FullName}");
                }

                var selection = Path.Combine(directory, ContentDirectoryVersion.BuildManifestHashFileName);
                if (!File.Exists(selection) || File.ReadAllText(selection).Trim() != version.buildManifestHash)
                    File.WriteAllText(selection, version.buildManifestHash);
                if (!version.package) MountPlayerContent();
            }

            var property = ContentDirectoryVersion.GetLoadPathProperty(version.directoryId);
            AddressablesRuntimeProperties.SetPropertyValue(property, directory);
            Mounts[directory] = (ContentDirectoryMountManager.EnsureMounted("{" + property + "}"), version.buildId);
            return version.buildManifestHash;
        }

        private static void MountPlayerContent()
        {
            foreach (var locator in Addressables.ResourceLocators.Where(locator => !locator.LocatorId.StartsWith(LocatorPrefix)))
            foreach (var path in locator.AllLocations.Select(location => (location.Data as ContentDirectoryAssetData)?.LoadPath)
                         .Where(path => path != null).Distinct())
                ContentDirectoryMountManager.EnsureMounted(path);
        }

        // Addressables registers this provider only when the main catalog uses content directories itself.
        private static void AddProvider<T>() where T : IResourceProvider, new()
        {
            var providers = Addressables.ResourceManager.ResourceProviders;
            if (providers.All(provider => provider.GetType() != typeof(T))) providers.Add(new T());
        }
#else
        public static void Load(string versionPath) => throw CreateUnsupportedException(versionPath);

        public static UniTask LoadAsync(string versionPath) => throw CreateUnsupportedException(versionPath);

        private static Exception CreateUnsupportedException(string versionPath)
        {
            return new NotSupportedException(
                $"Content directories require Unity 6.6, Addressables 4 and binary catalogs: {versionPath}");
        }
#endif
    }
}
