using System;
using System.Collections.Generic;
using System.Text;

namespace ChronicleOnline.Controls
{
    public interface IFaceGuideCameraView:IView
    {
        Func<Task> CapturePhotoRequested { get; set; }

        void NotifyAlignmentChanged(bool isAligned);
        void NotifyPhotoCaptured(byte[] photoBytes);
    }
    public partial class FaceGuideCameraView : View, IFaceGuideCameraView
    {
        public static readonly BindableProperty IsFaceAlignedProperty = BindableProperty.Create(
            nameof(IsFaceAligned),
            typeof(bool),
            typeof(FaceGuideCameraView),
            false,
            BindingMode.TwoWay);

        public bool IsFaceAligned
        {
            get => (bool)GetValue(IsFaceAlignedProperty);
            private set => SetValue(IsFaceAlignedProperty, value);
        }

        public event EventHandler<byte[]>? PhotoCaptured;

        public Func<Task>? CapturePhotoRequested { get; set; }

        public Task CapturePhotoAsync() => CapturePhotoRequested?.Invoke() ?? Task.CompletedTask;

        void IFaceGuideCameraView.NotifyAlignmentChanged(bool isAligned)
        {
            IsFaceAligned = isAligned;
        }
        void IFaceGuideCameraView.NotifyPhotoCaptured(byte[] photoBytes)
        {
            PhotoCaptured?.Invoke(this, photoBytes);
        }
    }
}
