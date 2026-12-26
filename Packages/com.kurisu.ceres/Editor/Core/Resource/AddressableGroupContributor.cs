#if UNITY_6000_6_OR_NEWER && CERES_ADDRESSABLES_4_2_OR_NEWER && !ENABLE_JSON_CATALOG
using System.Collections.Generic;
using System.Linq;
using Ceres.ContentPipeline;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;

namespace Ceres.Resource.Editor
{
    internal sealed class AddressableGroupContributor : IContentBuildGraphContributor
    {
        private readonly ResourceExportContext _context;

        public AddressableGroupContributor(ResourceExportContext context)
        {
            _context = context;
        }

        public string Id => "ceres.addressable-groups";

        public void Contribute(ContentBuildGraphContributionContext context)
        {
            context.AddScope(new ContentScopeDefinition(
                _context.Name, _context.Name, PlayerSettings.bundleVersion, defaultLocation: ContentLocation.Remote));
            foreach (var group in AddressableAssetSettingsDefaultObject.Settings.groups
                         .Where(group => group && (_context.AssetGroupFilter?.Invoke(group) ?? group.IncludeInBuild)))
            {
                var bundle = group.GetSchema<BundledAssetGroupSchema>();
                var directory = group.GetSchema<ContentDirectoryGroupSchema>();
                bool useDirectory = directory && directory.IsEnabled;
                if (!useDirectory && (!bundle || !bundle.IsEnabled)) continue;

                bool includeGuid = useDirectory || bundle.IncludeGUIDInCatalog;
                bool includeAddress = useDirectory || bundle.IncludeAddressInCatalog;
                bool includeLabels = useDirectory ? directory.IncludeLabelsInCatalog : bundle.IncludeLabelsInCatalog;
                bool includeFolders = useDirectory ? directory.IncludeFolderKeysInCatalog : bundle.IncludeFolderKeysInCatalog;
                bool includeChildren = useDirectory
                    ? directory.IncludeAddressesForFolderChildren
                    : bundle.IncludeAddressesForFolderChildren;
                // Only the content directory schema treats folder keys as labels.
                bool resolveFolder = !useDirectory || includeLabels;

                var entries = new List<AddressableAssetEntry>();
                foreach (var entry in group.entries) entry.GatherAllAssets(entries, true, true, false);
                foreach (var entry in entries)
                {
                    IEnumerable<string> keys = includeLabels ? entry.labels : Enumerable.Empty<string>();
                    if (includeGuid) keys = keys.Append(entry.guid);

                    bool keepAddress = true;
                    if (resolveFolder)
                    {
                        var folder = entry.GetCatalogFolderKey(includeFolders, includeChildren, out keepAddress);
                        if (folder != null) keys = keys.Append(folder);
                    }
                    context.AddAsset(new ContentAssetContribution(
                        _context.Name,
                        entry.guid,
                        entry.AssetPath,
                        includeAddress && keepAddress ? entry.address : null,
                        keys,
                        AssetDatabase.GetMainAssetTypeAtPath(entry.AssetPath)?.AssemblyQualifiedName,
                        ContentLocation.Remote,
                        ContentOwnership.Scope));
                }
            }
        }
    }
}
#endif
