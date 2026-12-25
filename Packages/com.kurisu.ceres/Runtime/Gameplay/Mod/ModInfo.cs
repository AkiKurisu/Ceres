using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Ceres.Gameplay.Mod
{
    /// <summary>
    /// Class defines mod's information
    /// </summary>
    [Serializable]
    public class ModInfo
    {
        public string apiVersion;
        
        public string authorName;
        
        public string modName;
        
        public string version;
        
        public string description;
        
        public byte[] modIconBytes;
        
#pragma warning disable UAC1015 // Serialized by Newtonsoft.Json
        public Dictionary<string, string> metaData = new();
#pragma warning restore UAC1015
        
        [JsonIgnore]
        public string FilePath { get; set; }
        
        [JsonIgnore]
        public string FullName => modName + '-' + version + '-' + apiVersion;
    }
}