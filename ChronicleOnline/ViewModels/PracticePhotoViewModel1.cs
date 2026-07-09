using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using ChronicleOnline.Controls;
using Microsoft.Maui.Controls;

namespace ChronicleOnline.ViewModels
{
    public class PracticePhotoViewModel1 : INotifyPropertyChanged, IQueryAttributable
    {
        private CaptureState _state = CaptureState.Idle;
        private ImageSource? _capturedImageSource;
        private byte[]? _capturedBytes;

        private FaceGuideCameraView1? _faceCameraView;
        private Action<byte[]>? _onPhotoCaptured;

        public CircleMaskDrawable1 MaskEngine { get; } = new CircleMaskDrawable1();

        public float ViewWidth { get; set; }
        public float ViewHeight { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public CaptureState State
        {
            get => _state;
            set
            {
                if (_state != value)
                {
                    _state = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsIdle));
                    OnPropertyChanged(nameof(IsCameraActive));
                    OnPropertyChanged(nameof(IsReview));
                    OnPropertyChanged(nameof(IsProfileVisible));
                }
            }
        }

        public bool IsIdle => State == CaptureState.Idle;
        public bool IsCameraActive => State == CaptureState.Camera;
        public bool IsReview => State == CaptureState.Review;
        public bool IsProfileVisible => State == CaptureState.Profile;

        public ImageSource? CapturedImageSource
        {
            get => _capturedImageSource;
            set
            {
                _capturedImageSource = value;
                OnPropertyChanged();
            }
        }

        public ICommand TakePhotoCommand { get; }
        public ICommand CaptureCommand { get; }
        public ICommand AcceptCommand { get; }
        public ICommand RejectCommand { get; }
        public ICommand CancelCommand { get; }

        public PracticePhotoViewModel1()
        {
            TakePhotoCommand = new Command(async () => await RequestPermissionAndStartAsync());
            CaptureCommand = new Command(async () => await CaptureAsync());
            AcceptCommand = new Command(async () => await AcceptAsync());
            RejectCommand = new Command(RetryCapture);
            CancelCommand = new Command(CancelCapture);
        }

        [Obsolete]
        public void AttachFaceCamera(FaceGuideCameraView1 cameraView)
        {
            if (_faceCameraView is not null)
                _faceCameraView.PhotoCaptured -= OnFacePhotoCaptured;

            _faceCameraView = cameraView;
            _faceCameraView.PhotoCaptured += OnFacePhotoCaptured;
        }

        [Obsolete]
        private async Task RequestPermissionAndStartAsync()
        {
            var status = await Permissions.CheckStatusAsync<Permissions.Camera>();

            if (status != PermissionStatus.Granted)
                status = await Permissions.RequestAsync<Permissions.Camera>();

            if (status == PermissionStatus.Granted)
            {
                State = CaptureState.Camera;
            }
            else
            {
                await Shell.Current.DisplayAlert(
                    "Camera Permission Needed",
                    "Please allow camera access to take a profile photo.",
                    "OK");
            }
        }

        private async Task CaptureAsync()
        {
            if (_faceCameraView is null)
                return;

            await _faceCameraView.CapturePhotoAsync();
        }

        [Obsolete]
        private void OnFacePhotoCaptured(object? sender, byte[] photoBytes)
        {
            try
            {
                byte[] croppedBytes = MaskEngine.CropToCircle(photoBytes, ViewWidth, ViewHeight);

                _capturedBytes = croppedBytes;
                CapturedImageSource = ImageSource.FromStream(() => new MemoryStream(croppedBytes));
                State = CaptureState.Review;
            }
            catch (Exception ex)
            {
                Shell.Current.DisplayAlert("Error processing photo", ex.Message, "OK");
                State = CaptureState.Camera;
            }
        }

        private async Task AcceptAsync()
        {
            if (_capturedBytes is not null)
            {
                _onPhotoCaptured?.Invoke(_capturedBytes);
            }
            State = CaptureState.Profile;
            await Task.CompletedTask;
        }

        private void RetryCapture()
        {
            _capturedBytes = null;
            CapturedImageSource = null;
            State = CaptureState.Camera;
        }

        private void CancelCapture()
        {
            _capturedBytes = null;
            CapturedImageSource = null;
            State = CaptureState.Idle;
        }

        public void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue("OnPhotoCaptured", out var callback) && callback is Action<byte[]> action)
            {
                _onPhotoCaptured = action;
            }
        }
    }
}