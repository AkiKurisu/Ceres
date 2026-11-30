using System;
using Cysharp.Threading.Tasks;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UGraphics = UnityEngine.Graphics;

namespace Ceres.Gameplay.Capture
{
    public enum ScreenshotMode
    {
        /// <summary>
        /// Take raw screenshot from camera.
        /// </summary>
        Camera,
        /// <summary>
        /// Take screenshot from current screen color buffer.
        /// </summary>
        Screen
    }
    
    public struct ScreenshotRequest
    {
        /// <summary>
        /// Whether capture raw frame from renderer
        /// </summary>
        public ScreenshotMode Mode;
        
        /// <summary>
        /// Capture camera used when enable <see cref="ScreenshotMode.Camera"/>
        /// </summary>
        public Camera Camera;

        /// <summary>
        /// Define capture destination
        /// </summary>
        public RenderTexture Destination;
    }
    
    public static partial class ScreenshotUtility
    {
#if UNITY_EDITOR
        /// <summary>
        /// Pumps an Editor update so Offscreen Capture can progress when the Game view is not repainting.
        /// </summary>
        private static UniTask WaitForNextEditorTickAsync()
        {
            if (Application.isBatchMode)
                return UniTask.CompletedTask;

            var completion = new UniTaskCompletionSource();

            void OnUpdate()
            {
                EditorApplication.update -= OnUpdate;
                completion.TrySetResult();
            }

            EditorApplication.update += OnUpdate;
            EditorApplication.QueuePlayerLoopUpdate();
            return completion.Task;
        }
#endif

        [BurstCompile]
        private struct LinearToGammaConvertJob : IJobParallelFor
        {
            [NativeDisableParallelForRestriction]
            public NativeArray<float> Data;

            public void Execute(int index)
            {
                Data[index] = Mathf.LinearToGammaSpace(Data[index]);
            }
        }
        
        public abstract class ScreenshotHandler : IDisposable
        {
            protected RenderTexture RenderTarget { get; }

            protected ScreenshotHandler(RenderTexture renderTarget)
            {
                RenderTarget = renderTarget;
            }
            
            public abstract void Execute();

            public virtual async UniTask ExecuteAsync(ScreenshotRequest request)
            {
                Execute();
                await UniTask.WaitForEndOfFrame();
            }

            public abstract void Dispose();
        }

        private sealed class ScreenScreenshotHandler : ScreenshotHandler
        {
            private RenderTexture _scratch;
            
            private bool _disposed;

            public ScreenScreenshotHandler(RenderTexture destination): base(destination)
            {

            }

            public override void Execute()
            {
                var screenSize = GameViewUtils.GetSizeOfMainGameView();
                _scratch = RenderTexture.GetTemporary((int)screenSize.x, (int)screenSize.y,
                    0, RenderTextureFormat.ARGB32);
                ScreenCapture.CaptureScreenshotIntoRenderTexture(_scratch);
                UGraphics.Blit(_scratch, RenderTarget, new Vector2(1f, -1f), new Vector2(0.0f, 1f)); // Flip in DX12 and Vulkan
            }

            public override async UniTask ExecuteAsync(ScreenshotRequest request)
            {
                await UniTask.WaitForEndOfFrame();
                Execute();
            }

            public override void Dispose()
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                if (_scratch)
                {
                    RenderTexture.ReleaseTemporary(_scratch);
                    _scratch = null;
                }
            }
        }

        private static ScreenshotHandler CreateHandler(ScreenshotRequest request, bool async) =>
            request.Mode == ScreenshotMode.Camera
                ? new CameraScreenshotHandler(request.Camera, request.Destination, async)
                : new ScreenScreenshotHandler(request.Destination);

        public static ScreenshotHandler CaptureScreenshot(ScreenshotRequest request)
        {
            Assert.IsTrue((bool)request.Destination);
            var handler = CreateHandler(request, async: false);
            try
            {
                handler.Execute();
                return handler;
            }
            catch
            {
                handler.Dispose();
                throw;
            }
        }

        public static async UniTask<ScreenshotHandler> CaptureScreenshotAsync(ScreenshotRequest request)
        {
            Assert.IsTrue((bool)request.Destination);
            var handler = CreateHandler(request, async: true);
            try
            {
                await handler.ExecuteAsync(request);
                return handler;
            }
            catch
            {
                handler.Dispose();
                throw;
            }
        }

        public static Texture2D CaptureActiveRenderTexture(int width, int height, TextureFormat format = TextureFormat.RGBA32)
        {
            Texture2D destination = new Texture2D(width, height, format, false);
            Rect rect = new Rect(0, 0, width, height);
            destination.ReadPixels(rect, 0, 0, false);
            return destination;
        }

        private static bool IsHDR(RenderTextureFormat renderTextureFormat)
        {
            return renderTextureFormat is RenderTextureFormat.ARGBHalf or RenderTextureFormat.ARGBFloat;
        }

        public static TextureFormat GetTextureFormat(RenderTextureFormat renderTextureFormat)
        {
            if (renderTextureFormat == RenderTextureFormat.ARGBHalf)
            {
                return TextureFormat.RGBAHalf;
            }
            
            if (renderTextureFormat == RenderTextureFormat.ARGBFloat)
            {
                return TextureFormat.RGBAFloat;
            }

            return TextureFormat.ARGB32;
        }

        private static void LinearToGamma(Texture2D texture2D)
        {
            var rawData = texture2D.GetRawTextureData<float>();
            var job = new LinearToGammaConvertJob
            {
                Data = rawData
            };
            JobHandle handle = job.Schedule(rawData.Length, 64);
            handle.Complete();
        }
        
        private static async UniTask LinearToGammaAsync(Texture2D texture2D)
        {
            var rawData = texture2D.GetRawTextureData<float>();
            var job = new LinearToGammaConvertJob
            {
                Data = rawData
            };
            var handle = job.Schedule(rawData.Length, 64);
            await handle.ToUniTask(PlayerLoopTiming.LastPostLateUpdate);
            handle.Complete();
        }
        
        public static Texture2D ToTexture2D(this RenderTexture renderTexture)
        {
            RenderTexture original = RenderTexture.active;
            RenderTexture.active = renderTexture;
            var destination = CaptureActiveRenderTexture(renderTexture.width, renderTexture.height, GetTextureFormat(renderTexture.format));
            RenderTexture.active = original;
            if (IsHDR(renderTexture.format))
            {
                LinearToGamma(destination);
            }
            return destination;
        }
        
        public static void ToTexture2DAsync(this RenderTexture renderTexture, Action<Texture2D> callback)
        {
            Assert.IsNotNull(callback);
            var textureFormat = GetTextureFormat(renderTexture.format);
            var destination = new Texture2D(renderTexture.width, renderTexture.height, textureFormat, false);

            AsyncGPUReadback.Request(renderTexture, 0, 
                0, destination.width, 0, destination.height, 0, 1, textureFormat, request => ReadbackAsync(request).Forget());
            return;

            async UniTask ReadbackAsync(AsyncGPUReadbackRequest request)
            {
                var rawData = request.GetData<byte>();
                var processedData = destination.GetRawTextureData<byte>();
                var slice = new NativeSlice<byte>(processedData, 0, rawData.Length);
                slice.CopyFrom(rawData);
                if (IsHDR(renderTexture.format))
                {
                    await LinearToGammaAsync(destination);
                }
                callback.Invoke(destination);
            }
        }
        
                
        /// <summary>
        /// Capture raw screenshot from renderer to a new <see cref="Texture2D"/>.
        /// </summary>
        /// <param name="camera"></param>
        /// <param name="size"></param>
        /// <param name="depthBuffer"></param>
        /// <param name="renderTextureFormat"></param>
        /// <returns></returns>
        public static Texture2D CaptureRawScreenshot(Camera camera, Vector2 size, 
            int depthBuffer = 24, RenderTextureFormat renderTextureFormat = RenderTextureFormat.ARGB32)
        {
            int antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing);
            var target = RenderTexture.GetTemporary((int)size.x, (int)size.y,
                depthBuffer, renderTextureFormat, RenderTextureReadWrite.Default, antiAliasing);
            try
            {
                using var handler = CaptureScreenshot(new ScreenshotRequest
                {
                    Camera = camera,
                    Destination = target,
                    Mode = ScreenshotMode.Camera
                });
                return target.ToTexture2D();
            }
            finally
            {
                RenderTexture.ReleaseTemporary(target);
            }
        }

        /// <summary>
        /// Capture screenshot to a new <see cref="Texture2D"/>. Need be called at the end of frame.
        /// </summary>
        /// <returns></returns>
        public static Texture2D CaptureScreenShotFromScreen()
        {
            var screenSize = GameViewUtils.GetSizeOfMainGameView();
#if UNITY_EDITOR
            return CaptureActiveRenderTexture((int)screenSize.x, (int)screenSize.y);
#else
            int antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing);
            var screenTexture = RenderTexture.GetTemporary((int)screenSize.x, (int)screenSize.y, 
                24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, antiAliasing);
            var handler = CaptureScreenshot(new ScreenshotRequest
            {
                Destination = screenTexture,
                Mode = ScreenshotMode.Screen
            });
            try
            {
                return screenTexture.ToTexture2D();
            }
            finally
            {
                handler.Dispose();
                RenderTexture.ReleaseTemporary(screenTexture);
            }
#endif
        }
        
        /// <summary>
        /// Capture screenshot to a new <see cref="Texture2D"/> in async. Need be called at the end of frame.
        /// </summary>
        /// <param name="onComplete"></param>
        public static async UniTask CaptureScreenshotAsync(Action<Texture2D> onComplete)
        {
            Assert.IsNotNull(onComplete);
            var screenSize = GameViewUtils.GetSizeOfMainGameView();
#if UNITY_EDITOR
            onComplete(CaptureActiveRenderTexture((int)screenSize.x, (int)screenSize.y));
            await UniTask.Yield();
#else
            int antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing);
            var screenTexture = RenderTexture.GetTemporary((int)screenSize.x, (int)screenSize.y,
                24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, antiAliasing);
            var handler = await CaptureScreenshotAsync(new ScreenshotRequest
            {
                Destination = screenTexture,
                Mode = ScreenshotMode.Screen
            });
            screenTexture.ToTexture2DAsync(result =>
            {
                onComplete.Invoke(result);
                handler.Dispose();
                RenderTexture.ReleaseTemporary(screenTexture);
            });
#endif
        }
    }
}
