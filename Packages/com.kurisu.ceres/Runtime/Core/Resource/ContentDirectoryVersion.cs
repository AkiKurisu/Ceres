using System;
using System.IO;
using UnityEngine;

namespace Ceres.Resource
{
    [Serializable]
    public sealed class ContentDirectoryArchive
    {
        public string name;
        public long size;
        public string sha256;
    }

    /// <summary>
    /// Selects one version of a content directory. Its catalog and build manifest are only valid together.
    /// </summary>
    [Serializable]
    public sealed class ContentDirectoryVersion
    {
        public const string FileName = "content-version.json";
        public const string BuildManifestHashFileName = "BuildManifestHash.txt";
        private const int CurrentSchemaVersion = 1;

        public int schemaVersion = CurrentSchemaVersion;
        public string buildId;
        public string directoryId;

        /// <summary>
        /// Content that is installed on its own, such as a mod. Loading it does not mount the content of the Player.
        /// </summary>
        public bool package;

        public string directory;
        public string buildManifestHash;
        public string catalog;
        public string catalogSha256;
        public ContentDirectoryArchive[] archives = Array.Empty<ContentDirectoryArchive>();

        public static string GetLoadPathProperty(string directoryId)
        {
            return "CERES_CONTENT_DIRECTORY_" + directoryId;
        }

        public static ContentDirectoryVersion Load(string path)
        {
            var version = JsonUtility.FromJson<ContentDirectoryVersion>(File.ReadAllText(path));
            if (version == null || version.schemaVersion != CurrentSchemaVersion ||
                string.IsNullOrEmpty(version.buildId) || string.IsNullOrEmpty(version.directoryId) ||
                string.IsNullOrEmpty(version.directory) || string.IsNullOrEmpty(version.buildManifestHash) ||
                string.IsNullOrEmpty(version.catalog) || string.IsNullOrEmpty(version.catalogSha256) ||
                version.archives is not { Length: > 0 })
            {
                throw new InvalidDataException($"Invalid content directory version: {path}");
            }
            return version;
        }
    }
}
