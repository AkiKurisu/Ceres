#if UNITY_6000_6_OR_NEWER && CERES_ADDRESSABLES_4_OR_NEWER && !ENABLE_JSON_CATALOG
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Text.RegularExpressions;
using Ceres.Resource;
using UnityEditor;
using UnityEngine;

namespace Ceres.ContentPipeline
{
    /// <summary>
    /// Builds content that is installed on its own, such as a mod, into a folder that can be moved as a whole.
    /// </summary>
    public static class ContentDirectoryPackage
    {
        private const string StorageRoot = "Library/CeresContentPipeline/packages";
        private const string CatalogName = "catalog.bin";
        private const string DirectoryName = "content";

        /// <param name="packageId">Stable identity. Packages loaded together need different identities.</param>
        /// <param name="graph">Complete content of the package.</param>
        /// <param name="outputPath">Folder that receives the package. Unrelated files in it are kept.</param>
        /// <param name="targetArchiveSizeBytes">Uncompressed content per archive.</param>
        public static void Build(
            string packageId,
            ContentBuildGraph graph,
            string outputPath,
            long targetArchiveSizeBytes = 512L * 1024L * 1024L)
        {
            var channel = "package-" + ContentPipelineHash.Short(packageId, 32);
            var storage = Path.Combine(StorageRoot, channel);
            try
            {
                var build = new ContentDirectoryBuildBackend().Build(new ContentPipelineBuildRequest
                {
                    Graph = graph,
                    OutputRoot = StorageRoot,
                    Channel = channel,
                    PlayerVersion = PlayerSettings.bundleVersion,
                    BuildKind = ContentPipelineBuildKind.Baseline,
                    TargetArchiveSizeBytes = targetArchiveSizeBytes
                });
                if (!build.Succeeded) ExceptionDispatchInfo.Capture(build.Exception).Throw();
                Export(build.OutputPath, outputPath);
            }
            finally
            {
                if (ContentPipelineFileSystem.DirectoryExists(storage))
                    ContentPipelineFileSystem.DeleteDirectory(storage, true);
            }
        }

        private static void Export(string buildPath, string outputPath)
        {
            var version = ContentDirectoryVersion.Load(Path.Combine(buildPath, ContentDirectoryVersion.FileName));
            var source = Path.GetFullPath(Path.Combine(buildPath, version.directory));
            var destination = Path.Combine(outputPath, DirectoryName);
            ContentPipelineFileSystem.CreateDirectory(destination);
            var archives = version.archives.Select(archive => archive.name).ToHashSet();
            foreach (var file in ContentPipelineFileSystem.GetFiles(destination, "content*.archive"))
            {
                var name = Path.GetFileName(file);
                if (!archives.Contains(name) && Regex.IsMatch(name, @"^content[0-9]+\.archive\z"))
                    ContentPipelineFileSystem.DeleteFile(file);
            }
            foreach (var name in archives.Append(ContentDirectoryVersion.BuildManifestHashFileName))
                ContentPipelineFileSystem.CopyFile(Path.Combine(source, name), Path.Combine(destination, name), true);
            ContentPipelineFileSystem.CopyFile(
                Path.Combine(buildPath, version.catalog), Path.Combine(outputPath, CatalogName), true);
            version.package = true;
            version.directory = DirectoryName;
            version.catalog = CatalogName;
            ContentPipelineFileSystem.WriteAllText(
                Path.Combine(outputPath, ContentDirectoryVersion.FileName),
                JsonUtility.ToJson(version, true),
                new UTF8Encoding(false));
        }
    }
}
#endif
