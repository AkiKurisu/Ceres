#if UNITY_6000_6_OR_NEWER && CERES_ADDRESSABLES_4_OR_NEWER && !ENABLE_JSON_CATALOG
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Ceres.Resource;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Content;
using UnityEditor.Build.Reporting;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.AddressableAssets.ResourceProviders;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.U2D;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Ceres.ContentPipeline
{
    /// <summary>
    /// Builds content as a Unity content directory.
    /// </summary>
    public sealed class ContentDirectoryBuildBackend : IContentBuildBackend
    {
        private const string BackendIdentity = "ceres-content-directory-backend-v1";
        private const string DirectoryContainerName = ContentBuildStorageMaintenance.ContentDirectoryContainerName;
        private const string StoredFilesName = "stored-files.txt";
        private const string CatalogName = "catalog.bin";
        private const string RootAssetFolder = "Library/BuildInstructions/CeresContentDirectory";
        private static readonly object BuildGate = new();

        public string Id => ContentBuildBackendIds.ContentDirectory;

        public ContentPipelineBuildResult Build(ContentPipelineBuildRequest request)
        {
            var result = new ContentPipelineBuildResult();
            try
            {
                lock (BuildGate)
                {
                    BuildInternal(request, result);
                }
            }
            catch (Exception exception)
            {
                result.Exception = exception;
                Debug.LogException(exception);
            }

            return result;
        }

        private static void BuildInternal(ContentPipelineBuildRequest request, ContentPipelineBuildResult output)
        {
            ValidateRequest(request);
            var stopwatch = Stopwatch.StartNew();
            var platformRoot = ContentPipelinePlatformPath.GetPlatformRoot(
                request.OutputRoot,
                request.Channel,
                request.Target);
            using var processLock = ContentBuildProcessLock.Acquire(platformRoot);
            var projectBuildRoot = Path.GetFullPath("Library/CeresContentPipeline");
            using var projectLock = ContentBuildProcessLock.Acquire(projectBuildRoot);

            var dependencies = ContentAssetBuildDependencies.Create(request.Graph, request.AssetBuildDependencyHashes);
            var snapshot = ContentBuildSnapshot.Create(request.Graph, dependencies);
            var addressablesVersion = UnityEditor.PackageManager.PackageInfo
                .FindForAssembly(typeof(AddressableAssetSettings).Assembly).version;
            var configurationFingerprint = ContentPipelineHash.Sha256(string.Join(
                "\n",
                BackendIdentity,
                request.Channel,
                request.Target,
                Application.unityVersion,
                addressablesVersion));
            var impactedScopes = Array.Empty<string>();
            PreviousVersion previous = null;
            if (request.BuildKind == ContentPipelineBuildKind.Update)
            {
                previous = PreviousVersion.Load(request, configurationFingerprint);
                impactedScopes = ContentBuildChangeValidator.Validate(previous.Manifest, snapshot);
                if (impactedScopes.Length == 0)
                {
                    SetUpToDate(output, previous);
                    return;
                }
                impactedScopes = impactedScopes
                    .Intersect(snapshot.Scopes.Select(scope => scope.id), StringComparer.Ordinal)
                    .ToArray();
            }

            var stagingRoot = Path.Combine(platformRoot, ".staging", Guid.NewGuid().ToString("N"));
            var stagedDirectory = Path.Combine(stagingRoot, "directory");
            var stagedVersion = Path.Combine(stagingRoot, "version");
            ContentPipelineFileSystem.CreateDirectory(stagedDirectory);
            ContentPipelineFileSystem.CreateDirectory(stagedVersion);
            try
            {
                var entries = CollectEntries(request.Graph, out var root);
                var layout = BuildDirectory(request, root, stagedDirectory);
                var files = layout.GetFiles();
                ContentDirectoryArchive[] newArchives = null;
                var directoryId = previous?.Version.directoryId;
                if (previous == null)
                {
                    newArchives = WriteArchives(files, stagedDirectory, 0, request.TargetArchiveSizeBytes);
                    directoryId = FindDirectoryId(
                        platformRoot,
                        string.Join("\n", configurationFingerprint, request.TargetArchiveSizeBytes, layout.BuildManifestHash),
                        newArchives);
                }

                var catalogPath = Path.Combine(stagedVersion, CatalogName);
                ContentPipelineFileSystem.WriteAllBytes(
                    catalogPath,
                    CreateCatalog(entries, directoryId, layout.BuildManifestHash));
                var catalogSha256 = ContentPipelineHash.Sha256File(catalogPath);
                if (previous != null &&
                    previous.Version.buildManifestHash == layout.BuildManifestHash &&
                    previous.Version.catalogSha256 == catalogSha256)
                {
                    SetUpToDate(output, previous);
                    return;
                }

                var storedFiles = previous?.StoredFiles ?? new HashSet<string>(StringComparer.Ordinal);
                newArchives ??= WriteArchives(
                    files.Where(file => !storedFiles.Contains(file.Name)).ToArray(),
                    stagedDirectory,
                    previous!.NextArchiveIndex,
                    request.TargetArchiveSizeBytes);
                storedFiles.UnionWith(files.Select(file => file.Name));

                var version = new ContentDirectoryVersion
                {
                    directoryId = directoryId,
                    directory = $"../../{DirectoryContainerName}/{directoryId}",
                    buildManifestHash = layout.BuildManifestHash,
                    catalog = CatalogName,
                    catalogSha256 = catalogSha256,
                    archives = (previous?.Version.archives ?? Array.Empty<ContentDirectoryArchive>())
                        .Concat(newArchives).ToArray()
                };
                version.buildId = ContentPipelineHash.Sha256(string.Join(
                    "\n",
                    ContentArtifactManifest.BuildIdentity,
                    request.BuildKind,
                    request.PlayerVersion,
                    request.Graph.Fingerprint,
                    configurationFingerprint,
                    previous?.Manifest.baselineId ?? string.Empty,
                    version.buildManifestHash,
                    version.catalogSha256,
                    string.Join("\n", version.archives.Select(archive => $"{archive.name}|{archive.size}|{archive.sha256}"))));

                var storedFilesPath = Path.Combine(stagedVersion, StoredFilesName);
                ContentPipelineFileSystem.WriteAllText(
                    storedFilesPath,
                    string.Join("\n", storedFiles.OrderBy(value => value, StringComparer.Ordinal)));
                var versionPath = Path.Combine(stagedVersion, ContentDirectoryVersion.FileName);
                ContentPipelineFileSystem.WriteAllText(versionPath, JsonUtility.ToJson(version, true));
                var manifest = new ContentArtifactManifest
                {
                    backend = ContentBuildBackendIds.ContentDirectory,
                    buildKind = request.BuildKind.ToString().ToLowerInvariant(),
                    buildId = version.buildId,
                    baselineId = previous?.Manifest.baselineId ?? version.buildId,
                    channel = request.Channel,
                    platform = request.Target.ToString(),
                    playerVersion = request.PlayerVersion,
                    graphFingerprint = request.Graph.Fingerprint,
                    configurationFingerprint = configurationFingerprint,
                    unityVersion = Application.unityVersion,
                    addressablesVersion = addressablesVersion,
                    scopes = snapshot.Scopes,
                    assets = snapshot.Assets,
                    impactedScopeIds = impactedScopes,
                    artifacts = new[]
                    {
                        CreateRecord(catalogPath, "catalog"),
                        CreateRecord(storedFilesPath, "metadata"),
                        CreateRecord(versionPath, "metadata")
                    }
                };
                manifest.Save(Path.Combine(stagedVersion, ContentBuildStore.ManifestFileName));

                CommitArchives(platformRoot, stagedDirectory, version, newArchives, previous != null);
                output.OutputPath = ContentBuildStore.Commit(platformRoot, stagedVersion, manifest);
                output.ManifestPath = Path.Combine(output.OutputPath, ContentBuildStore.ManifestFileName);
                output.Manifest = manifest;
                Debug.Log(
                    $"[Ceres.ContentPipeline] {request.BuildKind} '{manifest.buildId}' completed in " +
                    $"{stopwatch.Elapsed.TotalSeconds:F2}s. entries={entries.Count}, files={files.Length}, " +
                    $"newArchives={newArchives.Length}, newBytes={newArchives.Sum(archive => archive.size)}, " +
                    $"totalBytes={version.archives.Sum(archive => archive.size)}: {output.OutputPath}");
            }
            finally
            {
                if (ContentPipelineFileSystem.DirectoryExists(stagingRoot))
                    ContentPipelineFileSystem.DeleteDirectory(stagingRoot, true);
            }
        }

        private static void ValidateRequest(ContentPipelineBuildRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (request.Graph == null) throw new ArgumentException("Build graph is missing.", nameof(request));
            if (!request.Graph.IsBuildable)
            {
                throw new InvalidOperationException(
                    "Content graph is not buildable." + Environment.NewLine + string.Join(
                        Environment.NewLine,
                        request.Graph.Diagnostics
                            .Where(diagnostic => diagnostic.Severity == ContentDiagnosticSeverity.Error)
                            .Select(diagnostic => $"{diagnostic.Code}: {diagnostic.Message}")));
            }
            if (string.IsNullOrWhiteSpace(request.OutputRoot))
                throw new ArgumentException("Output root is empty.", nameof(request));
            if (string.IsNullOrWhiteSpace(request.PlayerVersion))
                throw new ArgumentException("Player version is empty.", nameof(request));
            if (request.TargetArchiveSizeBytes <= 0)
                throw new ArgumentException("Archive size must be positive.", nameof(request));
            if (request.Target != EditorUserBuildSettings.activeBuildTarget)
                throw new InvalidOperationException(
                    $"A content directory can only be built for the active target " +
                    $"{EditorUserBuildSettings.activeBuildTarget}, not {request.Target}.");
            if (request.BuildKind == ContentPipelineBuildKind.Update &&
                (string.IsNullOrWhiteSpace(request.BaselineManifestPath) ||
                 string.IsNullOrWhiteSpace(request.PreviousManifestPath)))
                throw new ArgumentException(
                    "An update build requires the baseline and the previous successful manifest.", nameof(request));
            var local = request.Graph.Assets.FirstOrDefault(node =>
                node.IsExplicit && node.Location == ContentLocation.Local);
            if (local != null)
                throw new NotSupportedException(
                    $"A content directory cannot leave '{local.AssetPath}' to the Player as local content.");
        }

        private static void SetUpToDate(ContentPipelineBuildResult output, PreviousVersion previous)
        {
            output.OutputPath = previous.Root;
            output.ManifestPath = Path.Combine(previous.Root, ContentBuildStore.ManifestFileName);
            output.Manifest = previous.Manifest;
            output.UpToDate = true;
            Debug.Log($"[Ceres.ContentPipeline] Update is up to date, reusing '{previous.Manifest.buildId}'.");
        }

        private static List<ContentCatalogDataEntry> CollectEntries(ContentBuildGraph graph, out AddressableRootAsset root)
        {
            root = ScriptableObject.CreateInstance<AddressableRootAsset>();
            var entries = new List<ContentCatalogDataEntry>();
            foreach (var node in graph.Assets.Where(node => node.IsExplicit)
                         .OrderBy(node => node.AssetId, StringComparer.Ordinal))
            {
                var address = string.IsNullOrWhiteSpace(node.Address) ? $"__content/{node.AssetId}" : node.Address;
                var keys = node.Labels.Prepend(address).ToArray();
                var mainType = GetRuntimeType(AssetDatabase.GetMainAssetTypeAtPath(node.AssetPath), node.AssetPath);
                if (mainType == typeof(SceneInstance))
                {
                    var guid = new GUID(AssetDatabase.AssetPathToGUID(node.AssetPath));
                    entries.Add(CreateEntry(mainType, node.AssetPath, keys, new ContentDirectoryAssetData
                    {
                        SceneId = root.AddScene(LoadableSceneIdEditorUtility.CreateLoadableSceneId(guid))
                    }));
                    continue;
                }
                if (mainType == typeof(SpriteAtlas))
                    throw new NotSupportedException($"Sprite atlases are not supported as content entries: {node.AssetPath}");

                var objects = new List<(int Id, Type Type, string Name)>();
                var iterator = new HierarchyIterator(node.AssetPath, false);
                do
                {
                    if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(iterator.entityId, out _, out var localId))
                        throw new InvalidOperationException($"Cannot identify an object of content asset '{node.AssetPath}'.");
                    var type = objects.Count == 0 ? mainType : GetSubAssetType(node.AssetPath, localId, iterator.entityId);
                    if (type == null) continue;
                    var id = root.AddAsset(LoadableObjectIdEditorUtility.CreateLoadableObjectId(iterator.entityId));
                    objects.Add((id, type, iterator.name));
                } while (iterator.Next(null));

                foreach (var group in objects.GroupBy(value => value.Type))
                {
                    entries.Add(CreateEntry(group.Key, node.AssetPath, keys, new ContentDirectoryAssetData
                    {
                        AssetId = group.First().Id,
                        SubAssetIds = group.Select(value => value.Id).ToArray()
                    }));
                }
                foreach (var group in objects.Skip(1).GroupBy(value => (value.Type, value.Name)))
                {
                    var name = $"[{group.Key.Name}]";
                    entries.Add(CreateEntry(
                        group.Key.Type,
                        node.AssetPath + name,
                        new[] { address + name },
                        new ContentDirectoryAssetData { AssetId = group.First().Id, SubAssetIds = new[] { group.First().Id } }));
                }
            }

            return entries;
        }

        private static ContentCatalogDataEntry CreateEntry(
            Type type,
            string internalId,
            string[] keys,
            ContentDirectoryAssetData data)
        {
            return new ContentCatalogDataEntry(
                type,
                internalId,
                typeof(NativeContentAssetEntryProvider).FullName,
                keys,
                null,
                data);
        }

        private static Type GetRuntimeType(Type type, string assetPath)
        {
            return AddressableAssetUtility.MapEditorTypeToRuntimeType(type, false) ??
                   throw new InvalidOperationException($"Content asset '{assetPath}' contains '{type}', which has no runtime type.");
        }

        private static Type GetSubAssetType(string assetPath, long localId, EntityId entityId)
        {
            // The asset database does not know the type of some imported objects, such as sprites, until they are loaded.
            var type = AssetDatabase.GetTypeFromPathAndFileID(assetPath, localId);
            if (type == null)
            {
                var asset = EditorUtility.EntityIdToObject(entityId);
                if (asset == null)
                    throw new InvalidOperationException($"Content asset '{assetPath}' contains an object that cannot be loaded.");
                type = asset.GetType();
            }
            return AddressableAssetUtility.MapEditorTypeToRuntimeType(type, false);
        }

        private static byte[] CreateCatalog(
            List<ContentCatalogDataEntry> entries,
            string directoryId,
            string buildManifestHash)
        {
            foreach (var entry in entries)
                ((ContentDirectoryAssetData)entry.Data).LoadPath =
                    "{" + ContentDirectoryVersion.GetLoadPathProperty(directoryId) + "}";
            var catalog = new BinaryContentCatalogData("content") { BuildResultHash = buildManifestHash };
            catalog.SetData(entries);
            return catalog.SerializeToByteArray();
        }

        private static ContentLayout BuildDirectory(
            ContentPipelineBuildRequest request,
            AddressableRootAsset root,
            string outputPath)
        {
            var shaderState = request.AssetBuildDependencyHashes is { Count: > 0 } hashes
                ? ContentPipelineHash.Sha256(string.Join(
                    "\n",
                    hashes.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Key + ":" + pair.Value)))
                : string.Empty;

            // Objects are resolved by GUID across all mounted directories, so every root needs its own stable one.
            var name = $"{request.Channel}-{request.Target}";
            var rootPath = $"{RootAssetFolder}/{name}.asset";
            try
            {
                Directory.CreateDirectory(RootAssetFolder);
                InternalEditorUtility.SaveToSerializedFileAndForget(new Object[] { root }, rootPath, true);
                File.WriteAllText(
                    rootPath + ".meta",
                    "fileFormatVersion: 2\nguid: " + ContentPipelineHash.Sha256(BackendIdentity + "\n" + name)[..32] +
                    "\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n");
                AssetDatabase.ImportAsset(rootPath, ImportAssetOptions.ForceSynchronousImport);
                using var cacheKey = ContentShaderCacheKey.Use(shaderState);
                var report = BuildPipeline.BuildContentDirectory(new BuildContentDirectoryParameters
                {
                    rootAssetPaths = new[] { rootPath },
                    outputPath = outputPath,
                    name = name,
                    options = BuildContentOptions.SkipExportToOutputPath
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException(
                        $"Content directory build {report.summary.result}: {report.SummarizeErrors()}");
                if (!BuildHistory.TryGetBuildReportDirectory(report.summary.buildSessionGuid, out var reportDirectory))
                    throw new DirectoryNotFoundException("Unity did not keep the report of the content directory build.");
                return ContentLayout.Load(Path.Combine(reportDirectory, "ContentLayout.json"));
            }
            finally
            {
                AssetDatabase.DeleteAsset(rootPath);
                if (root) Object.DestroyImmediate(root);
            }
        }

        private static ContentDirectoryArchive[] WriteArchives(
            ContentFile[] files,
            string directory,
            int firstIndex,
            long targetSize)
        {
            var groups = new List<List<ContentFile>>();
            long size = 0;
            foreach (var file in files)
            {
                if (groups.Count == 0 || size >= targetSize)
                {
                    groups.Add(new List<ContentFile>());
                    size = 0;
                }
                groups[^1].Add(file);
                size += file.Size;
            }

            var archives = new ContentDirectoryArchive[groups.Count];
            Parallel.For(0, groups.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, index =>
            {
                // Unity only mounts archives with this name.
                var name = $"content{firstIndex + index}.archive";
                var path = Path.Combine(directory, name);
                if (ContentBuildInterface.ArchiveAndCompress(
                        groups[index].Select(file => new ResourceFile
                        {
                            fileName = "uds:/" + file.Hash,
                            fileAlias = file.Name,
                            serializedFile = file.IsSerialized
                        }).ToArray(),
                        path,
                        UnityEngine.BuildCompression.LZ4) == 0)
                    throw new IOException($"Cannot write content archive: {path}");
                archives[index] = new ContentDirectoryArchive
                {
                    name = name,
                    size = ContentPipelineFileSystem.GetFileLength(path),
                    sha256 = ContentPipelineHash.Sha256File(path)
                };
            });
            return archives;
        }

        // Updates name their archives by index, so a baseline must not share a directory that already holds updates.
        private static string FindDirectoryId(string platformRoot, string identity, ContentDirectoryArchive[] archives)
        {
            for (var attempt = 0;; attempt++)
            {
                var directoryId = ContentPipelineHash.Sha256($"{identity}\n{attempt}")[..32];
                var directory = Path.Combine(platformRoot, DirectoryContainerName, directoryId);
                if (!ContentPipelineFileSystem.DirectoryExists(directory) ||
                    ContentPipelineFileSystem.GetFiles(directory, "*.archive").Length == archives.Length &&
                    archives.All(archive => IsStored(directory, archive)))
                    return directoryId;
            }
        }

        private static bool IsStored(string directory, ContentDirectoryArchive archive)
        {
            var path = Path.Combine(directory, archive.name);
            return ContentPipelineFileSystem.FileExists(path) &&
                   ContentPipelineFileSystem.GetFileLength(path) == archive.size &&
                   ContentPipelineHash.Sha256File(path) == archive.sha256;
        }

        private static void CommitArchives(
            string platformRoot,
            string stagedDirectory,
            ContentDirectoryVersion version,
            ContentDirectoryArchive[] newArchives,
            bool append)
        {
            var directory = Path.Combine(platformRoot, DirectoryContainerName, version.directoryId);
            if (!append)
            {
                if (ContentPipelineFileSystem.DirectoryExists(directory)) return;
                ContentPipelineFileSystem.WriteAllText(
                    Path.Combine(stagedDirectory, ContentDirectoryVersion.BuildManifestHashFileName),
                    version.buildManifestHash,
                    new UTF8Encoding(false));
                ContentPipelineFileSystem.CreateDirectory(Path.GetDirectoryName(directory)!);
                ContentPipelineFileSystem.MoveDirectory(stagedDirectory, directory);
                return;
            }

            foreach (var archive in newArchives)
            {
                var path = Path.Combine(directory, archive.name);
                if (IsStored(directory, archive)) continue;
                if (ContentPipelineFileSystem.FileExists(path)) ContentPipelineFileSystem.DeleteFile(path);
                ContentPipelineFileSystem.MoveFile(Path.Combine(stagedDirectory, archive.name), path);
            }
        }

        private static ContentArtifactRecord CreateRecord(string path, string kind)
        {
            return new ContentArtifactRecord
            {
                relativePath = Path.GetFileName(path),
                kind = kind,
                size = ContentPipelineFileSystem.GetFileLength(path),
                sha256 = ContentPipelineHash.Sha256File(path)
            };
        }

        private sealed class PreviousVersion
        {
            public string Root { get; private set; }

            public ContentArtifactManifest Manifest { get; private set; }

            public ContentDirectoryVersion Version { get; private set; }

            public HashSet<string> StoredFiles { get; private set; }

            public int NextArchiveIndex => Version.archives.Length;

            public static PreviousVersion Load(ContentPipelineBuildRequest request, string configurationFingerprint)
            {
                var baseline = ContentArtifactManifest.Load(request.BaselineManifestPath);
                ContentBuildStore.ValidateBackend(baseline, ContentBuildBackendIds.ContentDirectory);
                var manifest = ContentArtifactManifest.Load(request.PreviousManifestPath);
                if (baseline.playerVersion != request.PlayerVersion)
                    throw new InvalidOperationException(
                        $"The baseline was built for player version '{baseline.playerVersion}', not " +
                        $"'{request.PlayerVersion}'. Build a new baseline.");
                if (manifest.baselineId != baseline.buildId ||
                    manifest.configurationFingerprint != configurationFingerprint)
                    throw new InvalidOperationException(
                        "The channel, target, Unity or Addressables version changed since the baseline. Build a new baseline.");
                var root = Path.GetDirectoryName(Path.GetFullPath(request.PreviousManifestPath))!;
                return new PreviousVersion
                {
                    Root = root,
                    Manifest = manifest,
                    Version = ContentDirectoryVersion.Load(Path.Combine(root, ContentDirectoryVersion.FileName)),
                    StoredFiles = ContentPipelineFileSystem.ReadAllText(Path.Combine(root, StoredFilesName))
                        .Split('\n').ToHashSet(StringComparer.Ordinal)
                };
            }
        }

        private readonly struct ContentFile
        {
            public ContentFile(string hash, string category, long size)
            {
                Hash = hash;
                Size = size;
                IsSerialized = category == "contentfile";
                Name = hash + category switch
                {
                    "contentfile" => ".cf",
                    "manifest" => ".json",
                    "texture" or "mesh" => ".resS",
                    "audio" or "video" => ".resource",
                    _ => "." + category
                };
            }

            public string Hash { get; }

            public string Name { get; }

            public long Size { get; }

            public bool IsSerialized { get; }
        }

        [Serializable]
        private sealed class ContentLayout
        {
            public string BuildManifestHash;
            public BinaryArtifact[] BinaryArtifacts;

            [Serializable]
            public sealed class BinaryArtifact
            {
                public string ContentHash;
                public string Category;
                public long Size;
            }

            public static ContentLayout Load(string path)
            {
                var layout = JsonUtility.FromJson<ContentLayout>(ContentPipelineFileSystem.ReadAllText(path));
                if (string.IsNullOrEmpty(layout?.BuildManifestHash) || layout.BinaryArtifacts is not { Length: > 0 })
                    throw new InvalidDataException($"Unity's content layout is incomplete: {path}");
                return layout;
            }

            public ContentFile[] GetFiles()
            {
                return BinaryArtifacts
                    .Select(artifact => new ContentFile(artifact.ContentHash, artifact.Category, artifact.Size))
                    .GroupBy(file => file.Name, StringComparer.Ordinal)
                    .Select(group => group.First())
                    .OrderBy(file => file.Name, StringComparer.Ordinal)
                    .ToArray();
            }
        }
    }
}
#endif
