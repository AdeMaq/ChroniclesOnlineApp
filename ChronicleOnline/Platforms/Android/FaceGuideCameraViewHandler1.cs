#if ANDROID
using Android.Views;
using AndroidX.Camera.Core;
using AndroidX.Camera.Lifecycle;
using AndroidX.Camera.View;
using AndroidX.Core.Content;
using AndroidX.Lifecycle;
using Microsoft.Maui.Handlers;

using AndroidBitmap = Android.Graphics.Bitmap;
using AndroidMatrix = Android.Graphics.Matrix;
using AndroidView = Android.Views.View;
using BitmapFactory = Android.Graphics.BitmapFactory;
using ExifInterface = Android.Media.ExifInterface;
using MediaOrientation = Android.Media.Orientation;

namespace ChronicleOnline.Controls
{
    public class FaceGuideCameraViewHandler1 : ViewHandler<IFaceGuideCameraView1, AndroidView>
    {
        public static PropertyMapper<IFaceGuideCameraView1, FaceGuideCameraViewHandler1> Mapper = new(ViewHandler.ViewMapper);

        private PreviewView? _previewView;
        private ImageCapture? _imageCapture;

        public FaceGuideCameraViewHandler1() : base(Mapper) { }

        protected override AndroidView CreatePlatformView()
        {
            _previewView = new PreviewView(Context)
            {
                LayoutParameters = new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent)
            };
            _previewView.SetScaleType(PreviewView.ScaleType.FitCenter);
            return _previewView;
        }

        protected override void ConnectHandler(AndroidView platformView)
        {
            base.ConnectHandler(platformView);
            VirtualView.CapturePhotoRequested = CapturePhotoAsync;
            StartCamera();
        }

        private void StartCamera()
        {
            var mainExecutor = ContextCompat.GetMainExecutor(Context);
            var cameraProviderFuture = ProcessCameraProvider.GetInstance(Context);

            cameraProviderFuture.AddListener(new Java.Lang.Runnable(() =>
            {
                var cameraProvider = (ProcessCameraProvider)cameraProviderFuture.Get()!;
                var preview = new Preview.Builder().Build();
                preview.SetSurfaceProvider(mainExecutor, _previewView!.SurfaceProvider);

                _imageCapture = new ImageCapture.Builder()
                    .SetCaptureMode(ImageCapture.CaptureModeMinimizeLatency)
                    .Build();

                cameraProvider.UnbindAll();
                cameraProvider.BindToLifecycle((ILifecycleOwner)Context, CameraSelector.DefaultFrontCamera!, preview, _imageCapture);

            }), mainExecutor);
        }

        private async Task CapturePhotoAsync()
        {
            if (_imageCapture is null) return;

            var file = new Java.IO.File(Context.CacheDir, $"profile_{Guid.NewGuid()}.jpg");
            var outputOptions = new ImageCapture.OutputFileOptions.Builder(file).Build();
            var tcs = new TaskCompletionSource<bool>();

            _imageCapture.TakePicture(outputOptions, ContextCompat.GetMainExecutor(Context),
                new CaptureCallback(
                    onSaved: () => tcs.TrySetResult(true),
                    onError: _ => tcs.TrySetResult(false)));

            if (await tcs.Task)
            {
                try
                {
                    var rawBytes = GetRawPhotoBytes(file.AbsolutePath!);
                    VirtualView.NotifyPhotoCaptured(rawBytes);
                }
                finally
                {
                    file.Delete();
                }
            }
        }

        private byte[] GetRawPhotoBytes(string filePath)
        {
            var exif = new ExifInterface(filePath);
            var orientation = exif.GetAttributeInt(ExifInterface.TagOrientation, (int)MediaOrientation.Normal);

            var original = BitmapFactory.DecodeFile(filePath)!;
            var afterRotate = RotateBitmapIfNeeded(original, orientation);
            var mirrored = MirrorHorizontally(afterRotate);

            if (!ReferenceEquals(afterRotate, original)) afterRotate.Recycle();

            using var stream = new MemoryStream();
            mirrored.Compress(AndroidBitmap.CompressFormat.Jpeg!, 100, stream);
            mirrored.Recycle();
            original.Recycle();

            return stream.ToArray();
        }

        private static AndroidBitmap MirrorHorizontally(AndroidBitmap bitmap)
        {
            var matrix = new AndroidMatrix();
            matrix.PreScale(-1, 1);
            return AndroidBitmap.CreateBitmap(bitmap, 0, 0, bitmap.Width, bitmap.Height, matrix, true)!;
        }

        private static AndroidBitmap RotateBitmapIfNeeded(AndroidBitmap bitmap, int orientation)
        {
            int degrees = orientation switch
            {
                (int)MediaOrientation.Rotate90 => 90,
                (int)MediaOrientation.Rotate180 => 180,
                (int)MediaOrientation.Rotate270 => 270,
                _ => 0
            };

            if (degrees == 0) return bitmap;

            var matrix = new AndroidMatrix();
            matrix.PostRotate(degrees);
            return AndroidBitmap.CreateBitmap(bitmap, 0, 0, bitmap.Width, bitmap.Height, matrix, true)!;
        }

        class CaptureCallback : Java.Lang.Object, ImageCapture.IOnImageSavedCallback
        {
            private readonly Action _onSaved;
            private readonly Action<ImageCaptureException> _onError;

            public CaptureCallback(Action onSaved, Action<ImageCaptureException> onError)
            {
                _onSaved = onSaved;
                _onError = onError;
            }
            public void OnImageSaved(ImageCapture.OutputFileResults? results) => _onSaved();
            public void OnError(ImageCaptureException? exception) => _onError(exception!);
        }
    }
}
#endif