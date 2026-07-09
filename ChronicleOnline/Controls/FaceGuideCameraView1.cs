namespace ChronicleOnline.Controls
{
    public interface IFaceGuideCameraView1 : IView
    {
        Func<Task> CapturePhotoRequested { get; set; }
        void NotifyPhotoCaptured(byte[] photoBytes);
    }

    public partial class FaceGuideCameraView1 : View, IFaceGuideCameraView1
    {
        public event EventHandler<byte[]>? PhotoCaptured;
        public Func<Task>? CapturePhotoRequested { get; set; }

        public Task CapturePhotoAsync() => CapturePhotoRequested?.Invoke() ?? Task.CompletedTask;

        void IFaceGuideCameraView1.NotifyPhotoCaptured(byte[] photoBytes) =>
            PhotoCaptured?.Invoke(this, photoBytes);
    }
}
