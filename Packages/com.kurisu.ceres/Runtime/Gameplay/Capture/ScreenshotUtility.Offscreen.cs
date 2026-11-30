using System;
using Ceres.Capture;
using Cysharp.Threading.Tasks;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;
#if URP_INSTALL
using UnityEngine.Rendering.Universal;
#endif
using UObject = UnityEngine.Object;

namespace Ceres.Gameplay.Capture
{
    public static partial class ScreenshotUtility
    {
        /// <summary>
        /// Capture raw screenshot from renderer to a new <see cref="Texture2D"/> in async.
        /// </summary>
        /// <param name="camera"></param>
        /// <param name="size"></param>
        /// <param name="depthBuffer"></param>
        /// <param name="renderTextureFormat"></param>
        /// <returns></returns>
        public static async UniTask<Texture2D> CaptureRawScreenshotAsync(Camera camera, Vector2 size,
            int depthBuffer = 24, RenderTextureFormat renderTextureFormat = RenderTextureFormat.ARGB32)
        {
            var target = RenderTexture.GetTemporary((int)size.x, (int)size.y, depthBuffer,
                renderTextureFormat, RenderTextureReadWrite.Default);
            Texture2D picture = null;
            try
            {
                using var handler = await CaptureScreenshotAsync(new ScreenshotRequest
                {
                    Mode = ScreenshotMode.Camera,
                    Camera = camera,
                    Destination = target
                });
                picture = await ReadOffscreenScreenshotAsync(target);
                return picture;
            }
            catch
            {
                DestroyCaptureObject(picture);
                throw;
            }
            finally
            {
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private sealed class CameraScreenshotHandler : ScreenshotHandler
        {
            private readonly Camera _camera;
            private readonly bool _async;
            private Camera _renderCamera;
            private GameObject _captureCameraObject;
            private IOffscreenCaptureSession _capture;
            private bool _submitted;

            public CameraScreenshotHandler(Camera camera, RenderTexture destination, bool async)
                : base(destination)
            {
                _camera = camera;
                _async = async;
            }

            public override async UniTask ExecuteAsync(ScreenshotRequest request)
            {
#if UNITY_EDITOR
                // In the Editor, WaitForEndOfFrame can stall outside the Game view.
                if (!Application.isPlaying)
                    await WaitForNextEditorTickAsync();
                else
#endif
                    await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);

                try
                {
                    SubmitCamera();
                }
                catch
                {
                    if (_submitted)
                    {
                        try
                        {
                            await DrainOffscreenSubmissionAsync(RenderTarget);
                        }
                        catch (Exception exception)
                        {
                            Debug.LogException(exception);
                        }
                    }
                    throw;
                }
            }

            public override void Execute()
            {
                try
                {
                    SubmitCamera();
                }
                catch
                {
                    if (_submitted)
                        DestroyCaptureObject(ReadOffscreenPixels(RenderTarget, GetTextureFormat(RenderTarget.format), 1, 1));
                    throw;
                }
            }

            private void SubmitCamera()
            {
                if (!_camera)
                    throw new ArgumentException("Camera capture requires a source camera.");

                _captureCameraObject = new GameObject($"{_camera.name} Screenshot Camera")
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                _captureCameraObject.SetActive(false);
                _renderCamera = _captureCameraObject.AddComponent<Camera>();
                _renderCamera.CopyFrom(_camera);
                _renderCamera.enabled = false;
                _renderCamera.cameraType = CameraType.Game;
                if (_async)
                    _renderCamera.allowDynamicResolution = false;
                _renderCamera.transform.SetPositionAndRotation(_camera.transform.position, _camera.transform.rotation);
                _renderCamera.targetTexture = RenderTarget;
                CopyRenderPipelineCameraData(_camera, _renderCamera, _async);
                _captureCameraObject.SetActive(true);

                var activeTarget = RenderTexture.active;
                try
                {
                    if (!_async)
                    {
                        _submitted = true;
                        _renderCamera.Render();
                        return;
                    }

#if URP_INSTALL
                    if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset && SubmitWithVolumeStack())
                        return;
#endif
                    SubmitCapture();
                }
                finally
                {
                    RenderTexture.active = activeTarget;
                }
            }

#if URP_INSTALL
            private bool SubmitWithVolumeStack()
            {
                var volumes = VolumeManager.instance;
                var previous = volumes.stack;
                if (previous == null)
                    return false;

                var stack = volumes.CreateStack();
                try
                {
                    _renderCamera.TryGetComponent(out UniversalAdditionalCameraData data);
                    var trigger = data && data.volumeTrigger ? data.volumeTrigger : _renderCamera.transform;
                    LayerMask layerMask = data ? data.volumeLayerMask : (LayerMask)1;
                    // URP's single-camera request does not update the Volume stack.
                    volumes.Update(stack, trigger, layerMask);
                    volumes.stack = stack;
                    SubmitCapture();
                    return true;
                }
                finally
                {
                    volumes.stack = previous;
                    volumes.DestroyStack(stack);
                }
            }
#endif

            private void SubmitCapture()
            {
                _capture = RenderPipelineCaptureHooks.Current?.BeginOffscreenCapture(_camera, _renderCamera);
                Submit();
                if (_capture?.Status == OffscreenCaptureStatus.NeedsFinalRender)
                {
                    _capture.BeginFinalRender();
                    Submit();
                }

                if (_capture != null && _capture.Status != OffscreenCaptureStatus.Complete)
                    throw new InvalidOperationException($"Offscreen capture did not complete ({_capture.Status}).");
            }

            private void Submit()
            {
#if URP_INSTALL
                if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)
                {
                    var request = new UniversalRenderPipeline.SingleCameraRequest { destination = RenderTarget };
                    if (!RenderPipeline.SupportsRenderRequest(_renderCamera, request))
                        throw new NotSupportedException("The active URP cannot submit a offscreen capture request.");

                    _submitted = true;
                    RenderPipeline.SubmitRenderRequest(_renderCamera, request);
                    return;
                }
#endif
                if (GraphicsSettings.currentRenderPipeline != null)
                    throw new NotSupportedException("The active render pipeline does not support offscreen capture.");

                _submitted = true;
                _renderCamera.Render();
            }

            public override void Dispose()
            {
                try
                {
                    _capture?.Dispose();
                    _capture = null;
                }
                finally
                {
                    if (_renderCamera)
                        _renderCamera.targetTexture = null;
                    DestroyCaptureObject(_captureCameraObject);
                    _captureCameraObject = null;
                    _renderCamera = null;
                }
            }
        }

        private static void DestroyCaptureObject(UObject item)
        {
            if (!item)
                return;

            if (Application.isPlaying)
                UObject.Destroy(item);
            else
                UObject.DestroyImmediate(item);
        }

        private static bool CanReadBackAsynchronously => Application.isPlaying && SystemInfo.supportsAsyncGPUReadback;

        private static UniTask<Texture2D> ReadOffscreenScreenshotAsync(RenderTexture source)
        {
            if (!CanReadBackAsynchronously)
                return UniTask.FromResult(ReadOffscreenScreenshotPixels(source));

            var completion = new UniTaskCompletionSource<Texture2D>();
            bool hdr = IsHDR(source.format);
            AsyncGPUReadback.Request(source, 0, hdr ? TextureFormat.RGBAFloat : TextureFormat.RGBA32, request =>
            {
                if (request.hasError)
                {
                    completion.TrySetException(new InvalidOperationException("Offscreen screenshot GPU readback failed."));
                    return;
                }

                Texture2D texture = null;
                try
                {
                    texture = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                    if (hdr)
                        ConvertOffscreenHdr(request.GetData<Color>(), texture);
                    else
                        texture.LoadRawTextureData(request.GetData<byte>());

                    completion.TrySetResult(texture);
                }
                catch (Exception exception)
                {
                    DestroyCaptureObject(texture);
                    completion.TrySetException(exception);
                }
            });
            return completion.Task;
        }

        private static async UniTask DrainOffscreenSubmissionAsync(RenderTexture target)
        {
            if (CanReadBackAsynchronously)
            {
                var completion = new UniTaskCompletionSource();
                _ = AsyncGPUReadback.Request(target, 0, 0, 1, 0, 1, 0, 1, _ => completion.TrySetResult());
                await completion.Task;
                return;
            }

            DestroyCaptureObject(ReadOffscreenPixels(target, GetTextureFormat(target.format), 1, 1));
        }

        private static Texture2D ReadOffscreenScreenshotPixels(RenderTexture source)
        {
            var format = GetTextureFormat(source.format);
            var pixels = ReadOffscreenPixels(source, format, source.width, source.height);
            if (!IsHDR(source.format))
                return pixels;

            Texture2D picture = null;
            try
            {
                picture = new Texture2D(pixels.width, pixels.height, TextureFormat.RGBA32, false);
                if (format == TextureFormat.RGBAFloat)
                {
                    ConvertOffscreenHdr(pixels.GetRawTextureData<Color>(), picture);
                }
                else
                {
                    var input = pixels.GetPixels();
                    var output = picture.GetRawTextureData<Color32>();
                    for (int i = 0; i < input.Length; i++)
                        output[i] = OffscreenHdrToPngJob.ToLdr(input[i]);
                }
                return picture;
            }
            catch
            {
                DestroyCaptureObject(picture);
                throw;
            }
            finally
            {
                DestroyCaptureObject(pixels);
            }
        }

        private static Texture2D ReadOffscreenPixels(RenderTexture source, TextureFormat format, int width, int height)
        {
            var previous = RenderTexture.active;
            var pixels = new Texture2D(width, height, format, false);
            try
            {
                RenderTexture.active = source;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                return pixels;
            }
            catch
            {
                DestroyCaptureObject(pixels);
                throw;
            }
            finally
            {
                RenderTexture.active = previous;
            }
        }

        private static void ConvertOffscreenHdr(NativeArray<Color> input, Texture2D target)
        {
            var output = target.GetRawTextureData<Color32>();
            var job = new OffscreenHdrToPngJob { Input = input, Output = output };
            job.Schedule(output.Length, 64).Complete();
        }

        [BurstCompile]
        private struct OffscreenHdrToPngJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Color> Input;
            [WriteOnly] public NativeArray<Color32> Output;

            public void Execute(int index)
            {
                Output[index] = ToLdr(Input[index]);
            }

            internal static Color32 ToLdr(Color color)
            {
                return new Color(Mathf.LinearToGammaSpace(color.r), Mathf.LinearToGammaSpace(color.g),
                    Mathf.LinearToGammaSpace(color.b), color.a);
            }
        }

        private static void CopyRenderPipelineCameraData(Camera source, Camera target, bool useOffscreenCapture)
        {
#if URP_INSTALL
            CopyUniversalAdditionalCameraData(source, target, useOffscreenCapture);
#else
            // No URP camera data to copy.
#endif
            RenderPipelineCaptureHooks.Current?.CopyCameraData(source, target);
        }

#if URP_INSTALL
        private static void CopyUniversalAdditionalCameraData(Camera source, Camera target, bool useOffscreenCapture)
        {
            if (!source.TryGetComponent(out UniversalAdditionalCameraData sourceData))
            {
                return;
            }

            var targetData = target.GetComponent<UniversalAdditionalCameraData>();
            if (!targetData)
            {
                targetData = target.gameObject.AddComponent<UniversalAdditionalCameraData>();
            }

            targetData.renderShadows = sourceData.renderShadows;
            targetData.requiresDepthOption = sourceData.requiresDepthOption;
            targetData.requiresColorOption = sourceData.requiresColorOption;
            targetData.renderType = CameraRenderType.Base;
            targetData.cameraStack?.Clear();
            targetData.volumeLayerMask = sourceData.volumeLayerMask;
            targetData.volumeTrigger = sourceData.volumeTrigger ? sourceData.volumeTrigger : source.transform;
            targetData.renderPostProcessing = sourceData.renderPostProcessing;
            targetData.antialiasing = useOffscreenCapture && sourceData.antialiasing == AntialiasingMode.TemporalAntiAliasing
                ? AntialiasingMode.SubpixelMorphologicalAntiAliasing
                : sourceData.antialiasing;
            targetData.antialiasingQuality = sourceData.antialiasingQuality;
            targetData.stopNaN = sourceData.stopNaN;
            targetData.dithering = sourceData.dithering;
            targetData.allowXRRendering = false;
            targetData.allowHDROutput = sourceData.allowHDROutput;
            targetData.useScreenCoordOverride = sourceData.useScreenCoordOverride;
            targetData.screenSizeOverride = sourceData.screenSizeOverride;
            targetData.screenCoordScaleBias = sourceData.screenCoordScaleBias;
            if (!useOffscreenCapture)
                CopyTemporalAASettings(sourceData, targetData);
            CopyRenderer(sourceData, targetData);
        }

        private static void CopyTemporalAASettings(UniversalAdditionalCameraData sourceData,
            UniversalAdditionalCameraData targetData)
        {
            ref var sourceSettings = ref sourceData.taaSettings;
            ref var targetSettings = ref targetData.taaSettings;
            targetSettings.quality = sourceSettings.quality;
            targetSettings.baseBlendFactor = sourceSettings.baseBlendFactor;
            targetSettings.jitterScale = sourceSettings.jitterScale;
            targetSettings.mipBias = sourceSettings.mipBias;
            targetSettings.varianceClampScale = sourceSettings.varianceClampScale;
            targetSettings.contrastAdaptiveSharpening = sourceSettings.contrastAdaptiveSharpening;
        }

        private static void CopyRenderer(UniversalAdditionalCameraData sourceData,
            UniversalAdditionalCameraData targetData)
        {
            var asset = UniversalRenderPipeline.asset;
            var renderer = sourceData.scriptableRenderer;
            if (!asset || renderer == null)
            {
                return;
            }

            var renderers = asset.renderers;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == renderer)
                {
                    targetData.SetRenderer(i);
                    return;
                }
            }
        }
#endif
    }
}
