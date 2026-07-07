#if ANDROID
using Android.Gms.Extensions;
using AndroidX.Camera.Core;
using AndroidX.Camera.Lifecycle;
using AndroidX.Camera.View;
using AndroidX.Core.Content;
using AndroidX.Lifecycle;
using Java.Util.Concurrent;
using Microsoft.Maui.Handlers;
using Xamarin.Google.MLKit.Vision.Common;
using Xamarin.Google.MLKit.Vision.Face;
using AndroidView = Android.Views.View;

namespace ChronicleOnline.Controls
{
    public class FaceGuideCameraViewHandler : ViewHandler<IFaceGuideCameraView, AndroidView>
    {
        public static PropertyMapper<IFaceGuideCameraView, FaceGuideCameraViewHandler> Mapper = new(ViewHandler.ViewMapper);

        PreviewView? _previewView;
        ImageCapture? _imageCapture;
        IExecutorService? _cameraExecutor;
        IFaceDetector? _faceDetector;

        public FaceGuideCameraViewHandler() : base(Mapper) { }

        protected override AndroidView CreatePlatformView()
        {
            _previewView = new PreviewView(Context);
            return _previewView;
        }

        protected override void ConnectHandler(AndroidView platformView)
        {
            base.ConnectHandler(platformView);

            VirtualView.CapturePhotoRequested = CapturePhotoAsync;
            _cameraExecutor = Executors.NewSingleThreadExecutor();

            var options = new FaceDetectorOptions.Builder()
                .SetPerformanceMode(FaceDetectorOptions.PerformanceModeFast)
                .Build();
            _faceDetector = FaceDetection.GetClient(options);

            StartCamera();
        }

        void StartCamera()
        {
            var context = Context;
            var cameraProviderFuture = ProcessCameraProvider.GetInstance(context);

            cameraProviderFuture.AddListener(new Java.Lang.Runnable(() =>
            {
                var cameraProvider = (ProcessCameraProvider)cameraProviderFuture.Get()!;
                var mainExecutor = ContextCompat.GetMainExecutor(context);

                var preview = new Preview.Builder().Build();
                preview.SetSurfaceProvider(mainExecutor, _previewView!.SurfaceProvider);

                _imageCapture = new ImageCapture.Builder()
                    .SetCaptureMode(ImageCapture.CaptureModeMinimizeLatency)
                    .Build();

                var analysis = new ImageAnalysis.Builder()
                    .SetBackpressureStrategy(ImageAnalysis.StrategyKeepOnlyLatest)
                    .Build();
                analysis.SetAnalyzer(_cameraExecutor!, new FaceAnalyzer(OnAlignmentEvaluated, _faceDetector!));

                var selector = CameraSelector.DefaultFrontCamera;

                cameraProvider.UnbindAll();
                cameraProvider.BindToLifecycle(
                    (ILifecycleOwner)context,
                    selector,
                    preview,
                    _imageCapture,
                    analysis);

            }), ContextCompat.GetMainExecutor(context));
        }

        void OnAlignmentEvaluated(bool isAligned) =>
            MainThread.BeginInvokeOnMainThread(() => VirtualView.NotifyAlignmentChanged(isAligned));

        async Task CapturePhotoAsync()
        {
            if (_imageCapture is null)
                return;

            var file = new Java.IO.File(Context.CacheDir, $"profile_{Guid.NewGuid()}.jpg");
            var outputOptions = new ImageCapture.OutputFileOptions.Builder(file).Build();
            var tcs = new TaskCompletionSource<bool>();

            _imageCapture.TakePicture(outputOptions, ContextCompat.GetMainExecutor(Context),
                new CaptureCallback(
                    onSaved: () => tcs.TrySetResult(true),
                    onError: _ => tcs.TrySetResult(false)));

            var success = await tcs.Task;
            if (success)
            {
                var bytes = File.ReadAllBytes(file.AbsolutePath!);
                VirtualView.NotifyPhotoCaptured(bytes);
                file.Delete();
            }
        }

        protected override void DisconnectHandler(AndroidView platformView)
        {
            _cameraExecutor?.Shutdown();
            _faceDetector?.Close();
            base.DisconnectHandler(platformView);
        }

        class CaptureCallback : Java.Lang.Object, ImageCapture.IOnImageSavedCallback
        {
            readonly Action _onSaved;
            readonly Action<ImageCaptureException> _onError;

            public CaptureCallback(Action onSaved, Action<ImageCaptureException> onError)
            {
                _onSaved = onSaved;
                _onError = onError;
            }

            public void OnImageSaved(ImageCapture.OutputFileResults? outputFileResults) => _onSaved();
            public void OnError(ImageCaptureException? exception) => _onError(exception!);
        }

        class FaceAnalyzer : Java.Lang.Object, ImageAnalysis.IAnalyzer
        {
            readonly Action<bool> _callback;
            readonly IFaceDetector _detector;

            public FaceAnalyzer(Action<bool> callback, IFaceDetector detector)
            {
                _callback = callback;
                _detector = detector;
            }

            public Android.Util.Size? GetDefaultTargetResolution() => null;

            public int GetTargetCoordinateSystem() => ImageAnalysis.CoordinateSystemOriginal;

            public void Analyze(IImageProxy? image)
            {
                if (image is null)
                    return;

                var mediaImage = image.Image;
                if (mediaImage is null)
                {
                    image.Close();
                    return;
                }

                var inputImage = InputImage.FromMediaImage(mediaImage, image.ImageInfo!.RotationDegrees);
                _ = ProcessFrameAsync(inputImage, image);
            }

            async Task ProcessFrameAsync(InputImage inputImage, IImageProxy image)
            {
                try
                {
                    var faces = await _detector.Process(inputImage).AsAsync<Java.Util.IList>();
                    bool aligned = faces is not null
                        && faces.Size() == 1
                        && IsCentered((Face)faces.Get(0)!, inputImage.Width, inputImage.Height);

                    System.Diagnostics.Debug.WriteLine($"[FaceAnalyzer] faces={faces?.Size() ?? 0} aligned={aligned}");
                    _callback(aligned);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[FaceAnalyzer] EXCEPTION: {ex}");
                    _callback(false);
                }
                finally
                {
                    image.Close();
                }
            }

            static bool IsCentered(Face face, int frameWidth, int frameHeight)
            {
                var box = face.BoundingBox;
                var cx = box.CenterX();
                var cy = box.CenterY();
                var faceWidthRatio = (float)box.Width() / frameWidth;

                bool centered = Math.Abs(cx - frameWidth / 2f) < frameWidth * 0.15f
                              && Math.Abs(cy - frameHeight / 2f) < frameHeight * 0.15f;
                bool goodSize = faceWidthRatio > 0.35f && faceWidthRatio < 0.75f;

                System.Diagnostics.Debug.WriteLine(
                    $"[FaceAnalyzer] cx={cx} cy={cy} frame={frameWidth}x{frameHeight} ratio={faceWidthRatio} centered={centered} goodSize={goodSize}");

                return centered && goodSize;
            }
        }


    }
}
#endif