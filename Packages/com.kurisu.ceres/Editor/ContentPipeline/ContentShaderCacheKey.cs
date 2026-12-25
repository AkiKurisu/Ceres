#if UNITY_6000_6_OR_NEWER
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;

namespace Ceres.ContentPipeline
{
    // Unity caches processed shaders by callback version and reads the version again for every build, so this empty
    // callback adds the current state to the cache key.
    [StateVersion]
    internal sealed class ContentShaderCacheKey : IPreprocessShaders, IPreprocessComputeShaders
    {
        private static uint _version = 1;

        public int callbackOrder => 0;

        public static IDisposable Use(string state)
        {
            _version = string.IsNullOrEmpty(state)
                ? 1
                : uint.Parse(state[..8], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new Scope();
        }

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
        }

        public void OnProcessComputeShader(ComputeShader shader, string kernelName, IList<ShaderCompilerData> data)
        {
        }

        private sealed class StateVersionAttribute : BuildCallbackVersionAttribute
        {
            public StateVersionAttribute() : base(_version)
            {
            }
        }

        private sealed class Scope : IDisposable
        {
            public void Dispose() => _version = 1;
        }
    }
}
#endif
