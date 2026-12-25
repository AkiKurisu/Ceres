using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ceres.ContentPipeline
{
    public static class ContentBuildBackendIds
    {
        public const string AssetBundle = "asset-bundle";
        public const string ContentDirectory = "content-directory";
    }

    public interface IContentBuildBackend
    {
        string Id { get; }

        ContentPipelineBuildResult Build(ContentPipelineBuildRequest request);
    }

    public static class ContentBuildStore
    {
        internal const string ManifestFileName = "artifact-manifest.json";
        internal const string BaselinePointerName = "current-baseline.json";
        internal const string UpdatePointerName = "latest-update-candidate.json";

        public static string GetCurrentBaselineManifestPath(
            string outputRoot,
            string channel,
            BuildTarget target)
        {
            var platformRoot = ContentPipelinePlatformPath.GetPlatformRoot(outputRoot, channel, target);
            return GetPointerManifestPath(
                platformRoot,
                BaselinePointerName,
                ContentPipelineBuildKind.Baseline);
        }

        public static string GetCurrentContentManifestPath(
            string outputRoot,
            string channel,
            BuildTarget target)
        {
            var platformRoot = ContentPipelinePlatformPath.GetPlatformRoot(outputRoot, channel, target);
            var baselinePath = GetPointerManifestPath(
                platformRoot,
                BaselinePointerName,
                ContentPipelineBuildKind.Baseline);
            if (string.IsNullOrEmpty(baselinePath)) return string.Empty;
            var updatePath = GetPointerManifestPath(
                platformRoot,
                UpdatePointerName,
                ContentPipelineBuildKind.Update);
            if (string.IsNullOrEmpty(updatePath)) return baselinePath;
            var baseline = ContentArtifactManifest.Load(baselinePath);
            var update = ContentArtifactManifest.Load(updatePath);
            return string.Equals(update.baselineId, baseline.baselineId, StringComparison.Ordinal) &&
                   string.Equals(
                       update.configurationFingerprint,
                       baseline.configurationFingerprint,
                       StringComparison.Ordinal)
                ? updatePath
                : baselinePath;
        }

        internal static string Commit(string platformRoot, string stagingRoot, ContentArtifactManifest manifest)
        {
            var isBaseline = manifest.buildKind == "baseline";
            var committedPath = Path.Combine(platformRoot, isBaseline ? "baselines" : "updates", manifest.buildId);
            ContentPipelineFileSystem.CreateDirectory(Path.GetDirectoryName(committedPath)!);
            var committedManifest = Path.Combine(committedPath, ManifestFileName);
            if (ContentPipelineFileSystem.DirectoryExists(committedPath))
            {
                if (!ContentPipelineFileSystem.FileExists(committedManifest) ||
                    !string.Equals(
                        ContentArtifactManifest.Load(committedManifest).buildId,
                        manifest.buildId,
                        StringComparison.Ordinal))
                {
                    throw new IOException($"Committed content directory already exists with different data: {committedPath}");
                }

                ContentPipelineFileSystem.DeleteDirectory(stagingRoot, true);
            }
            else
            {
                ContentPipelineFileSystem.MoveDirectory(stagingRoot, committedPath);
            }

            if (isBaseline)
            {
                var staleUpdatePointer = Path.Combine(platformRoot, UpdatePointerName);
                if (ContentPipelineFileSystem.FileExists(staleUpdatePointer))
                    ContentPipelineFileSystem.DeleteFile(staleUpdatePointer);
            }
            ContentPipelineFileSystem.AtomicWrite(
                Path.Combine(platformRoot, isBaseline ? BaselinePointerName : UpdatePointerName),
                JsonUtility.ToJson(new ContentBuildPointer
                {
                    buildId = manifest.buildId,
                    manifest = ContentPipelineFileSystem.MakeRelative(platformRoot, committedManifest)
                }, true));
            return committedPath;
        }

        internal static void ValidateBackend(ContentArtifactManifest manifest, string backendId)
        {
            if (string.Equals(manifest.backend, backendId, StringComparison.Ordinal)) return;
            throw new InvalidOperationException(
                $"The current baseline was built by '{manifest.backend}' and cannot be updated by '{backendId}'. " +
                "Build a new baseline.");
        }

        private static string GetPointerManifestPath(
            string platformRoot,
            string pointerName,
            ContentPipelineBuildKind expectedKind)
        {
            var pointerPath = Path.Combine(platformRoot, pointerName);
            if (!ContentPipelineFileSystem.FileExists(pointerPath)) return string.Empty;
            var pointer = JsonUtility.FromJson<ContentBuildPointer>(
                ContentPipelineFileSystem.ReadAllText(pointerPath));
            if (pointer == null ||
                string.IsNullOrWhiteSpace(pointer.buildId) ||
                string.IsNullOrWhiteSpace(pointer.manifest))
            {
                throw new InvalidDataException($"Content build pointer is invalid: {pointerPath}");
            }
            var manifestPath = Path.GetFullPath(Path.Combine(platformRoot, pointer.manifest));
            if (!ContentPipelineFileSystem.IsWithin(manifestPath, platformRoot))
                throw new InvalidDataException($"Content build pointer escapes its platform root: {pointerPath}");
            if (!ContentPipelineFileSystem.FileExists(manifestPath))
                throw new FileNotFoundException("Content build pointer target is missing.", manifestPath);
            var manifest = ContentArtifactManifest.Load(manifestPath);
            var expectedKindValue = expectedKind.ToString().ToLowerInvariant();
            if (!string.Equals(pointer.buildId, manifest.buildId, StringComparison.Ordinal) ||
                !string.Equals(manifest.buildKind, expectedKindValue, StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    $"Content build pointer identity does not match its {expectedKindValue} manifest: {pointerPath}");
            }
            return manifestPath;
        }

        [Serializable]
        private sealed class ContentBuildPointer
        {
            public string buildId;
            public string manifest;
        }
    }
}
