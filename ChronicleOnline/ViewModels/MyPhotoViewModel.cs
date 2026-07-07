using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using ChronicleOnline.Controls;
using Microsoft.Maui.Controls;

namespace ChronicleOnline.ViewModels
{
    public enum CaptureState
    {
        Idle,
        Camera,
        Review,
        Profile 
    }

    public class MyPhotoViewModel : INotifyPropertyChanged, IQueryAttributable
    {
        private bool _isFaceAligned;
        private CaptureState _state = CaptureState.Idle;
        private ImageSource? _capturedImageSource;
        private byte[]? _capturedBytes;

        private FaceGuideCameraView? _faceCameraView;
        private Action<byte[]>? _onPhotoCaptured;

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
                    OnPropertyChanged(nameof(IsProfileVisible)); // Notify UI about profile view
                }
            }
        }

        public bool IsIdle => State == CaptureState.Idle;
        public bool IsCameraActive => State == CaptureState.Camera;
        public bool IsReview => State == CaptureState.Review;
        public bool IsProfileVisible => State == CaptureState.Profile; // Expose to XAML

        public bool IsFaceAligned
        {
            get => _isFaceAligned;
            set
            {
                if (_isFaceAligned != value)
                {
                    _isFaceAligned = value;
                    OnPropertyChanged();
                    ((Command)CaptureCommand).ChangeCanExecute();
                }
            }
        }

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

        public MyPhotoViewModel()
        {
            TakePhotoCommand = new Command(async () => await RequestPermissionAndStartAsync());

            CaptureCommand = new Command(
                execute: async () => await CaptureAsync(),
                canExecute: () => IsFaceAligned);

            AcceptCommand = new Command(async () => await AcceptAsync());
            RejectCommand = new Command(RetryCapture);
            CancelCommand = new Command(CancelCapture);
        }

        public void AttachFaceCamera(FaceGuideCameraView cameraView)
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

        private void OnFacePhotoCaptured(object? sender, byte[] photoBytes)
        {
            _capturedBytes = photoBytes;
            CapturedImageSource = ImageSource.FromStream(() => new MemoryStream(photoBytes));
            State = CaptureState.Review;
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
            IsFaceAligned = false;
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