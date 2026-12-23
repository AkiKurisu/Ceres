using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UObject = UnityEngine.Object;

namespace Ceres
{
    [Serializable]
    internal class UObjectLink
    {
        public int instanceId;
#if UNITY_6000_7_OR_NEWER
        public ulong entityId;
#endif
        public UObject linkedObject;

        public UObjectLink(UObject uObject)
        {
            linkedObject = uObject;
#if UNITY_6000_7_OR_NEWER
            entityId = EntityId.ToULong(uObject.GetEntityId());
#else
            instanceId = uObject.GetInstanceID();
#endif
        }

        public static string Resolve(UObjectLink[] uobjectLinks, string serializedData)
        {
            var obj = JObject.Parse(serializedData);
            foreach (var prop in obj.Descendants().OfType<JProperty>().ToList())
            {
                var link = FindLink(uobjectLinks, prop);
                if (link == null) continue;

                var id = prop.Value;
                var linkedObject = link.linkedObject;
#if UNITY_6000_7_OR_NEWER
                prop.Value = linkedObject == null ? 0UL : EntityId.ToULong(linkedObject.GetEntityId());
#else
                prop.Value = linkedObject == null ? 0 : linkedObject.GetInstanceID();
#endif
                if (linkedObject && CeresLogger.LogUObjectRelink)
                {
                    CeresLogger.Log($"Relink UObject {id} to {linkedObject.name} {prop.Value}");
                }
            }

            return obj.ToString();
        }

        public static string NormalizeSerializedDataForHash(UObjectLink[] uobjectLinks, string serializedData)
        {
            if (uobjectLinks == null || uobjectLinks.Length == 0 || string.IsNullOrEmpty(serializedData))
            {
                return serializedData;
            }

            JObject obj;
            try
            {
                obj = JObject.Parse(serializedData);
            }
            catch
            {
                return serializedData;
            }
            var changed = false;
            foreach (var prop in obj.Descendants().OfType<JProperty>().ToList())
            {
                if (FindLink(uobjectLinks, prop) != null)
                {
                    prop.Value = 0;
                    changed = true;
                }
            }

            return changed ? obj.ToString(Newtonsoft.Json.Formatting.None) : serializedData;
        }
        
        public static void Parse(ref UObjectLink[] uobjectLinks, string serializedData)
        {
#if UNITY_EDITOR
            var obj = JObject.Parse(serializedData);
            foreach (var prop in obj.Descendants().OfType<JProperty>())
            {
                if (prop.Name != "instanceID" || prop.Value.Type != JTokenType.Integer) continue;
#if UNITY_6000_7_OR_NEWER
                var id = (decimal)prop.Value;
                if (id <= 0) continue;
                var uObject = UnityEditor.EditorUtility.EntityIdToObject(EntityId.FromULong((ulong)id));
#elif UNITY_6000_3_OR_NEWER
                var uObject = UnityEditor.EditorUtility.EntityIdToObject((int)prop.Value);
#else
                var uObject = UnityEditor.EditorUtility.InstanceIDToObject((int)prop.Value);
#endif
                if (uObject)
                {
                    Ceres.Collections.ArrayUtils.Add(ref uobjectLinks, new UObjectLink(uObject));
                }
            }
#endif
        }

        private static UObjectLink FindLink(UObjectLink[] uobjectLinks, JProperty prop)
        {
            if (prop.Name != "instanceID" || prop.Value.Type != JTokenType.Integer) return null;

            // A saved graph can contain signed instance IDs or full-width unsigned entity IDs.
            var id = (decimal)prop.Value;
            if (id == 0) return null;
            foreach (var link in uobjectLinks)
            {
#if UNITY_6000_7_OR_NEWER
                if (link?.entityId == id) return link;
#endif
                if (link?.instanceId == id) return link;
            }

            return null;
        }
    }
}
