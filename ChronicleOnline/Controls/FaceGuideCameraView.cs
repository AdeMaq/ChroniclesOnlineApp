using System;
using System.Collections.Generic;
using System.Text;

namespace ChronicleOnline.Controls
{
    public interface IFaceGuideCameraView:IView
    {
        Func<Task> CapturePhotoRequested { get; set; }
        void NotifyPhotoCaptured(byte[] photoBytes);
    }
    public partial class FaceGuideCameraView : View, IFaceGuideCameraView
    {

        public event EventHandler<byte[]>? PhotoCaptured;

        public Func<Task>? CapturePhotoRequested { get; set; }

        public Task CapturePhotoAsync() => CapturePhotoRequested?.Invoke() ?? Task.CompletedTask;


        void IFaceGuideCameraView.NotifyPhotoCaptured(byte[] photoBytes)
        {
            PhotoCaptured?.Invoke(this, photoBytes);
        }
    }
}
