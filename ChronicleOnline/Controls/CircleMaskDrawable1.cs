using Microsoft.Maui.Graphics;
using SkiaSharp;

namespace ChronicleOnline.Controls
{
    public class CircleMaskDrawable1 : IDrawable
    {
        public float CircleCenterX { get; private set; }
        public float CircleCenterY { get; private set; }
        public float CircleRadius { get; private set; }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            CircleCenterX = dirtyRect.Width / 2f;
            CircleCenterY = dirtyRect.Height / 2f;
            CircleRadius = Math.Min(dirtyRect.Width, dirtyRect.Height) * 0.35f;

            canvas.SaveState();

            var path = new PathF();
            path.AppendRectangle(0, 0, dirtyRect.Width, dirtyRect.Height);
            path.AppendCircle(CircleCenterX, CircleCenterY, CircleRadius);

            canvas.FillColor = Color.FromRgba(0, 0, 0, 180);
            canvas.FillPath(path, WindingMode.EvenOdd);

            canvas.StrokeColor = Colors.White;
            canvas.StrokeSize = 3;
            canvas.DrawCircle(CircleCenterX, CircleCenterY, CircleRadius);

            canvas.RestoreState();
        }

        [Obsolete]
        public byte[] CropToCircle(byte[] originalImageBytes, float viewWidth, float viewHeight)
        {
            using var sourceBitmap = SKBitmap.Decode(originalImageBytes);
            if (sourceBitmap == null) return originalImageBytes;

            float scaleX = sourceBitmap.Width / viewWidth;
            float scaleY = sourceBitmap.Height / viewHeight;

            float pixelCenterX = CircleCenterX * scaleX;
            float pixelCenterY = CircleCenterY * scaleY;
            float pixelRadius = CircleRadius * Math.Max(scaleX, scaleY);
            int diameter = (int)(pixelRadius * 2);

            using var outputBitmap = new SKBitmap(diameter, diameter);
            using var canvas = new SKCanvas(outputBitmap);
            canvas.Clear(SKColors.Transparent);

            using var clipPath = new SKPath();
            clipPath.AddCircle(pixelRadius, pixelRadius, pixelRadius);
            canvas.ClipPath(clipPath, SKClipOperation.Intersect, true);

            var srcRect = new SKRect(
                pixelCenterX - pixelRadius,
                pixelCenterY - pixelRadius,
                pixelCenterX + pixelRadius,
                pixelCenterY + pixelRadius);

            var destRect = new SKRect(0, 0, diameter, diameter);
            canvas.DrawBitmap(sourceBitmap, srcRect, destRect);

            using var image = SKImage.FromBitmap(outputBitmap);
            using var data = image.Encode(SKEncodedImageFormat.Jpeg, 100);
            return data.ToArray();
        }
    }
}