#if CERES_ADDRESSABLES_4_OR_NEWER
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
                         .Where(group => group && (_context.AssetGroupFilter?.Invoke(group) ?? true)))
            {
                var schema = group.GetSchema<BundledAssetGroupSchema>();
                var entries = new List<AddressableAssetEntry>();
                foreach (var entry in group.entries) entry.GatherAllAssets(entries, true, true, false);
                foreach (var entry in entries)
                {
                    IEnumerable<string> keys = !schema || schema.IncludeLabelsInCatalog ? entry.labels : Enumerable.Empty<string>();
                    if (!schema || schema.IncludeGUIDInCatalog) keys = keys.Append(entry.guid);
                    context.AddAsset(new ContentAssetContribution(
                        _context.Name,
                        entry.guid,
                        entry.AssetPath,
                        !schema || schema.IncludeAddressInCatalog ? entry.address : null,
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
