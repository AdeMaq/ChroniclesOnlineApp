#if ANDROID
using Android.Content;
using Android.Gms.Extensions;
using Android.Views;
using Android.Widget;
using AndroidX.Camera.Core;
using AndroidX.Camera.Lifecycle;
using AndroidX.Camera.View;
using AndroidX.Core.Content;
using AndroidX.Lifecycle;
using Java.Util.Concurrent;
using Microsoft.Maui.Handlers;

using AndroidBitmap = Android.Graphics.Bitmap;
using AndroidCanvas = Android.Graphics.Canvas;
using AndroidColor = Android.Graphics.Color;
using AndroidLayerType = Android.Views.LayerType;
using AndroidMatrix = Android.Graphics.Matrix;
using AndroidPaint = Android.Graphics.Paint;
using AndroidPaintFlags = Android.Graphics.PaintFlags;
using AndroidPorterDuff = Android.Graphics.PorterDuff;
using AndroidPorterDuffXfermode = Android.Graphics.PorterDuffXfermode;
using AndroidRectF = Android.Graphics.RectF;

using AndroidView = Android.Views.View;
using BitmapFactory = Android.Graphics.BitmapFactory;
using ExifInterface = Android.Media.ExifInterface;
using MediaOrientation = Android.Media.Orientation;

namespace ChronicleOnline.Controls
{
    public class FaceGuideCameraViewHandler : ViewHandler<IFaceGuideCameraView, AndroidView>
    {
        public static PropertyMapper<IFaceGuideCameraView, FaceGuideCameraViewHandler> Mapper = new(ViewHandler.ViewMapper);
        const float CircleDiameterDp = 320f;

        FrameLayout? _container;
        PreviewView? _previewView;
        CircleMaskView? _maskView;
        ImageCapture? _imageCapture;
        IExecutorService? _cameraExecutor;

        public FaceGuideCameraViewHandler() : base(Mapper) { }

        protected override AndroidView CreatePlatformView()
        {
            var context = Context;
            _container = new FrameLayout(context);

            _previewView = new PreviewView(context)
            {
                LayoutParameters = new FrameLayout.LayoutParams(
                    ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent)
            };

            _previewView.SetScaleType(PreviewView.ScaleType.FitCenter);

            var density = context.Resources!.DisplayMetrics!.Density;
            var circleDiameterPx = CircleDiameterDp * density;

            _maskView = new CircleMaskView(context, circleDiameterPx)
            {
                LayoutParameters = new FrameLayout.LayoutParams(
                    ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent)
            };

            _container.AddView(_previewView);
            _container.AddView(_maskView);

            return _container;
        }

        protected override void ConnectHandler(AndroidView platformView)
        {
            base.ConnectHandler(platformView);

            VirtualView.CapturePhotoRequested = CapturePhotoAsync;
            _cameraExecutor = Executors.NewSingleThreadExecutor();

            StartCamera();
        }

        void StartCamera()
        {
            var context = Context;
            var mainExecutor = ContextCompat.GetMainExecutor(context);
            var cameraProviderFuture = ProcessCameraProvider.GetInstance(context);

            cameraProviderFuture.AddListener(new Java.Lang.Runnable(() =>
            {
                var cameraProvider = (ProcessCameraProvider)cameraProviderFuture.Get()!;

                var preview = new Preview.Builder().Build();
                preview.SetSurfaceProvider(mainExecutor, _previewView!.SurfaceProvider);

                _imageCapture = new ImageCapture.Builder()
                    .SetCaptureMode(ImageCapture.CaptureModeMinimizeLatency)
                    .Build();

                var selector = CameraSelector.DefaultFrontCamera!;

                cameraProvider.UnbindAll();
                cameraProvider.BindToLifecycle(
                    (ILifecycleOwner)context,
                    selector,
                    preview,
                    _imageCapture!);

            }), mainExecutor);
        }

        async Task CapturePhotoAsync()
        {
            if (_imageCapture is null || _previewView is null || _maskView is null)
                return;

            var file = new Java.IO.File(Context.CacheDir, $"profile_{Guid.NewGuid()}.jpg");
            var outputOptions = new ImageCapture.OutputFileOptions.Builder(file).Build();
            var tcs = new TaskCompletionSource<bool>();

            _imageCapture.TakePicture(outputOptions, ContextCompat.GetMainExecutor(Context),
                new CaptureCallback(
                    onSaved: () => tcs.TrySetResult(true),
                    onError: _ => tcs.TrySetResult(false)));

            var success = await tcs.Task;
            if (!success)
                return;

            try
            {
                var croppedBytes = CropToCircle(file.AbsolutePath!);
                VirtualView.NotifyPhotoCaptured(croppedBytes);
            }
            finally
            {
                file.Delete();
            }
        }

        async Task CapturedPhotoAsync()
        {
            if (_imageCapture is null || _previewView is null || _maskView is null)
                return;

            var file = new Java.IO.File(Context.CacheDir, $"profile_{Guid.NewGuid()}.jpg");
            var outputOptions = new ImageCapture.OutputFileOptions.Builder(file).Build();
            var tcs = new TaskCompletionSource<bool>();

            _imageCapture.TakePicture(outputOptions, ContextCompat.GetMainExecutor(Context),
                new CaptureCallback(
                    onSaved: () => tcs.TrySetResult(true),
                    onError: _ => tcs.TrySetResult(false)));

            var success = await tcs.Task;
            if (!success)
                return;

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

        byte[] CropToCircle(string filePath)
        {
            var exif = new ExifInterface(filePath);
            var orientation = exif.GetAttributeInt(ExifInterface.TagOrientation, (int)MediaOrientation.Normal);

            var original = BitmapFactory.DecodeFile(filePath)!;
            var afterRotate = RotateBitmapIfNeeded(original, orientation);

            var rotated = MirrorHorizontally(afterRotate);
            if (!ReferenceEquals(afterRotate, original))
                afterRotate.Recycle();

            var circleBounds = _maskView!.GetCircleBoundsPx();
            int previewWidth = _previewView!.Width;
            int previewHeight = _previewView.Height;

            float photoWidth = rotated.Width;
            float photoHeight = rotated.Height;

            float scale = Math.Min(previewWidth / photoWidth, previewHeight / photoHeight);
            float displayedWidth = photoWidth * scale;
            float displayedHeight = photoHeight * scale;
            float offsetX = (previewWidth - displayedWidth) / 2f;
            float offsetY = (previewHeight - displayedHeight) / 2f;

            float circleXInDisplayed = circleBounds.Left - offsetX;
            float circleYInDisplayed = circleBounds.Top - offsetY;

            int cropX = (int)(circleXInDisplayed / scale);
            int cropY = (int)(circleYInDisplayed / scale);
            int cropSize = (int)(circleBounds.Width() / scale);

            cropX = Math.Max(0, Math.Min(cropX, rotated.Width - 1));
            cropY = Math.Max(0, Math.Min(cropY, rotated.Height - 1));
            cropSize = Math.Min(cropSize, Math.Min(rotated.Width - cropX, rotated.Height - cropY));

            var square = AndroidBitmap.CreateBitmap(rotated, cropX, cropY, cropSize, cropSize)!;

            var output = AndroidBitmap.CreateBitmap(cropSize, cropSize, AndroidBitmap.Config.Argb8888!)!;
            using (var canvas = new AndroidCanvas(output))
            using (var paint = new AndroidPaint(AndroidPaintFlags.AntiAlias))
            {
                paint.Color = AndroidColor.White;
                canvas.DrawCircle(cropSize / 2f, cropSize / 2f, cropSize / 2f, paint);
                paint.SetXfermode(new AndroidPorterDuffXfermode(AndroidPorterDuff.Mode.SrcIn));
                canvas.DrawBitmap(square, 0, 0, paint);
            }

            using var stream = new MemoryStream();
            output.Compress(AndroidBitmap.CompressFormat.Png!, 100, stream);

            square.Recycle();
            output.Recycle();
            rotated.Recycle();
            if (!ReferenceEquals(rotated, original))
                original.Recycle();

            return stream.ToArray();
        }

        static AndroidBitmap MirrorHorizontally(AndroidBitmap bitmap)
        {
            var matrix = new AndroidMatrix();
            matrix.PreScale(-1, 1);
            return AndroidBitmap.CreateBitmap(bitmap, 0, 0, bitmap.Width, bitmap.Height, matrix, true)!;
        }

        static AndroidBitmap RotateBitmapIfNeeded(AndroidBitmap bitmap, int orientation)
        {
            int degrees = orientation switch
            {
                (int)MediaOrientation.Rotate90 => 90,
                (int)MediaOrientation.Rotate180 => 180,
                (int)MediaOrientation.Rotate270 => 270,
                _ => 0
            };

            if (degrees == 0)
                return bitmap;

            var matrix = new AndroidMatrix();
            matrix.PostRotate(degrees);
            return AndroidBitmap.CreateBitmap(bitmap, 0, 0, bitmap.Width, bitmap.Height, matrix, true)!;
        }

        protected override void DisconnectHandler(AndroidView platformView)
        {
            _cameraExecutor?.Shutdown();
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

        class CircleMaskView : AndroidView
        {
            readonly AndroidPaint _clearPaint;
            readonly AndroidPaint _strokePaint;

            public float CircleDiameterPx { get; }

            public CircleMaskView(Context context, float circleDiameterPx) : base(context)
            {
                CircleDiameterPx = circleDiameterPx;

                SetLayerType(AndroidLayerType.Software, null);

                _clearPaint = new AndroidPaint(AndroidPaintFlags.AntiAlias);
                _clearPaint.SetXfermode(new AndroidPorterDuffXfermode(AndroidPorterDuff.Mode.Clear));

                _strokePaint = new AndroidPaint(AndroidPaintFlags.AntiAlias)
                {
                    Color = AndroidColor.White,
                    StrokeWidth = 6
                };
                _strokePaint.SetStyle(AndroidPaint.Style.Stroke);
            }

            public AndroidRectF GetCircleBoundsPx()
            {
                float cx = Width / 2f;
                float cy = Height / 2f;
                float r = CircleDiameterPx / 2f;
                return new AndroidRectF(cx - r, cy - r, cx + r, cy + r);
            }

            protected override void OnDraw(AndroidCanvas canvas)
            {
                base.OnDraw(canvas);
                if (canvas is null)
                    return;

                canvas.DrawColor(AndroidColor.Black);

                var bounds = GetCircleBoundsPx();
                float radius = CircleDiameterPx / 2f;

                canvas.DrawCircle(bounds.CenterX(), bounds.CenterY(), radius, _clearPaint);
                canvas.DrawCircle(bounds.CenterX(), bounds.CenterY(), radius, _strokePaint);
            }

        }

        byte[] GetRawPhotoBytes(string filePath)
        {
            var exif = new ExifInterface(filePath);
            var orientation = exif.GetAttributeInt(ExifInterface.TagOrientation, (int)MediaOrientation.Normal);

            var original = BitmapFactory.DecodeFile(filePath)!;
            var afterRotate = RotateBitmapIfNeeded(original, orientation);

            var mirrored = MirrorHorizontally(afterRotate);
            if (!ReferenceEquals(afterRotate, original))
                afterRotate.Recycle();

            using var stream = new MemoryStream();
            mirrored.Compress(AndroidBitmap.CompressFormat.Jpeg!, 100, stream);

            mirrored.Recycle();
            if (!ReferenceEquals(afterRotate, original))
                original.Recycle();

            return stream.ToArray();
        }
    }
}
#endif
