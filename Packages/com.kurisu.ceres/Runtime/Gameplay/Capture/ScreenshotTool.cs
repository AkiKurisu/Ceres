using System.Collections;
using Ceres.Flow;
using Ceres.Flow.Annotations;
using Ceres.RuntimeConsole;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;
using UnityEngine.Scripting;
using UObject = UnityEngine.Object;

namespace Ceres.Gameplay.Capture
{
    public sealed class ScreenshotTool : 
        FlowGraphObject
    {
        [Range(1, 4)]
        [SerializeField]
        private int superSize = 1;

        public int SuperSize
        {
            get => superSize;
            set => superSize = Mathf.Clamp(value, 1, 4);
        }

        [SerializeField] 
        private Camera sourceCamera;

        public Camera SourceCamera
        {
            get => sourceCamera;
            set => sourceCamera = value;
        }

        [SerializeField] 
        private ScreenshotMode screenshotMode;

        public ScreenshotMode ScreenshotMode
        {
            get => screenshotMode;
            set => screenshotMode = value;
        }

        [SerializeField] 
        private bool enableHDR = true;

        public bool EnableHDR
        {
            get => enableHDR;
            set => enableHDR = value;
        }
        
        private static bool _capturingOffscreen;

        private Texture2D _captureTex;

#if UNITY_EDITOR
        [SerializeField] 
        private bool openFolderAfterCapture = true;
#endif
        
        private static readonly Subject<Unit> OnScreenshotStartSubject = new();
        
        private static readonly Subject<Unit> OnScreenshotEndSubject = new();
        
        /// <summary>
        /// Fired on any screenshot start.
        /// </summary>
        public static Observable<Unit> OnScreenshotStart => OnScreenshotStartSubject;

        /// <summary>
        /// Fired on any screenshot end.
        /// </summary>
        public static Observable<Unit> OnScreenshotEnd => OnScreenshotEndSubject;

        private void OnDestroy()
        {
            DestroySafe(_captureTex);
        }

        private Camera GetCamera()
        {
            if (!sourceCamera) sourceCamera = Camera.main;
            return sourceCamera;
        }

        private async UniTask TakeScreenshotAsync()
        {
            if (_capturingOffscreen)
                return;

            _capturingOffscreen = true;
            bool screenCapture = false;
            bool saved = false;
            try
            {
                DestroySafe(_captureTex);
                _captureTex = null;

                // Can modify settings here
                OnTakeScreenshotStart();

                // Capture
                if (ScreenshotMode == ScreenshotMode.Screen)
                {
                    StartCoroutine(TakeScreenScreenshot());
                    screenCapture = true;
                    return;
                }

                var picture = await ScreenshotUtility.CaptureRawScreenshotAsync(GetCamera(),
                    GameViewUtils.GetSizeOfMainGameView() * SuperSize,
                    renderTextureFormat: EnableHDR ? RenderTextureFormat.ARGBFloat : RenderTextureFormat.ARGB32);

                if (!this)
                {
                    DestroySafe(picture);
                    return;
                }

                _captureTex = picture;
                var png = await EncodeOffscreenPictureAsync(picture);
                GalleryUtility.SavePngToGallery(png);
                saved = true;
            }
            finally
            {
                try
                {
                    if (!screenCapture)
                        FinishScreenshot(saved);
                }
                finally
                {
                    _capturingOffscreen = false;
                }
            }
        }

        private IEnumerator TakeScreenScreenshot()
        {
            yield return new WaitForEndOfFrame();
            ScreenshotUtility.CaptureScreenshotAsync(ProcessScreenPicture).Forget();
        }

        private void ProcessScreenPicture(Texture2D picture)
        {
            // Encode
            _captureTex = picture;
            GalleryUtility.SavePngToGallery(picture.EncodeToPNG());
            FinishScreenshot(saved: true);
        }

        private void FinishScreenshot(bool saved)
        {
            try
            {
                OnTakeScreenshotEnd();
#if UNITY_EDITOR
                if (saved && openFolderAfterCapture && Application.isEditor)
                    System.Diagnostics.Process.Start(GalleryUtility.SnapshotFolderPath);
#endif
            }
            finally
            {
#if UNITY_EDITOR
                DestroySafe(_captureTex);
                _captureTex = null;
#endif
            }
        }

        private static UniTask<byte[]> EncodeOffscreenPictureAsync(Texture2D picture)
        {
#if UNITY_WEBGL
            return UniTask.FromResult(picture.EncodeToPNG());
#else
            if (!Application.isPlaying)
                return UniTask.FromResult(picture.EncodeToPNG());

            var data = picture.GetRawTextureData<byte>().ToArray();
            var format = picture.graphicsFormat;
            uint width = (uint)picture.width, height = (uint)picture.height;
            return UniTask.RunOnThreadPool(() => ImageConversion.EncodeArrayToPNG(data, format, width, height));
#endif
        }

        private static void DestroySafe(UObject uObject)
        {
            if (!uObject)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(uObject);
            }
            else
            {
                DestroyImmediate(uObject);
            }
        }

        /// <summary>
        /// Take a screenshot by tool current settings.
        /// </summary>
        [ExecutableFunction]
        public void TakeScreenshot()
        {
            TakeScreenshotAsync().Forget();
        }

        /// <summary>
        /// Get last screenshot if it exists.
        /// </summary>
        /// <returns></returns>
        [ExecutableFunction]
        public Texture2D GetLastScreenshot()
        {
            return _captureTex;
        }

        /// <summary>
        /// Process before taken screenshot
        /// </summary>
        [ImplementableEvent]
        public void OnTakeScreenshotStart()
        {
            OnScreenshotStartSubject.OnNext(Unit.Default);
        }

        /// <summary>
        /// Process after taken screenshot
        /// </summary>
        [ImplementableEvent]
        public void OnTakeScreenshotEnd()
        {
            OnScreenshotEndSubject.OnNext(Unit.Default);
        }
        
        [Preserve]
        public static class ScreenshotCommands
        {
            [Preserve]
            [ConsoleMethod("screenshot", "Take a screenshot")]
            public static void TakeScreenshot()
            {
                TakeScreenshot(false, 1);
            }

            [Preserve]
            [ConsoleMethod("screenshot", "Take a screenshot with more settings. " +
                                             "includeUI: Whether to include overlay ui; " +
                                             "superSize: Image supersize when `includeUI` is off.")]
            public static void TakeScreenshot(bool includeUI, int superSize)
            {
                var tool = new GameObject().AddComponent<ScreenshotTool>();
                tool.superSize = superSize;
                tool.screenshotMode = includeUI ? ScreenshotMode.Screen : ScreenshotMode.Camera;
                tool.SetGraphData(new FlowGraphData()); // Empty graph
                tool.TakeScreenshot();
                OnScreenshotEnd.DelayFrame(1).Subscribe(_ => Destroy(tool.gameObject)).AddTo(tool);
            }
        }
    }
}
