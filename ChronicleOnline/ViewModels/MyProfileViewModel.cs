using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using ChronicleOnline.Models;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Maui.Views;
using Microsoft.Maui.Controls;

namespace ChronicleOnline.ViewModels
{
    public class MyProfileViewModel : INotifyPropertyChanged
    {
        private bool _isCameraVisible;
        private bool _isNameConfirmed;
        private CameraInfo? _selectedCamera;
        private IReadOnlyList<CameraInfo>? _availableCameras = new List<CameraInfo>();

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public Profile Profile { get; } = new Profile();

        public bool IsCameraVisible
        {
            get => _isCameraVisible;
            set { if (_isCameraVisible != value) 
                
                    _isCameraVisible = value; 
                    OnPropertyChanged();  
            }
        }

        public CameraInfo? SelectedCamera
        {
            get => _selectedCamera;
            set { if (_selectedCamera != value) 
                    _selectedCamera = value; 
                    OnPropertyChanged(); 
            }
        }

        public bool IsNameConfirmed
        {
            get => _isNameConfirmed;
            set { if (_isNameConfirmed != value) 
                    _isNameConfirmed = value; 
                    OnPropertyChanged(); 
            }
        }

        public ICommand UploadPictureCommand { get; }
        public ICommand OpenCameraCommand { get; }
        public ICommand CancelCameraCommand { get; }
        public ICommand ConfirmNameCommand { get; }
        public ICommand EditNameCommand { get; }
        public ICommand SwitchCameraCommand { get; }

        public MyProfileViewModel()
        {
            UploadPictureCommand = new Command(async () => await UploadPictureAsync());
            OpenCameraCommand = new Command(async () => await OpenCameraAsync());
            SwitchCameraCommand = new Command(async() => await SwitchCameraAsync());
            CancelCameraCommand = new Command(() => IsCameraVisible = false);

            ConfirmNameCommand = new Command(
                execute: () => IsNameConfirmed = true,
                canExecute: () => !string.IsNullOrWhiteSpace(Profile.Name));

            EditNameCommand = new Command(() => IsNameConfirmed = false);

            Profile.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(Profile.Name))
                    ((Command)ConfirmNameCommand).ChangeCanExecute();
            };
        }

        [Obsolete]
        private async Task UploadPictureAsync()
        {
            var status = await Permissions.RequestAsync<Permissions.StorageRead>();
            if (status != PermissionStatus.Granted)
            {
                await Shell.Current.DisplayAlert(
                    "Permission Required",
                    "Photo library access is required to upload a profile picture.",
                    "Open Settings",
                    "Cancel");
                return;
            }
            var result = await MediaPicker.Default.PickPhotoAsync();
            if (result is null)
                return;

            using var stream = await result.OpenReadAsync();
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);

            Profile.PictureSource = ImageSource.FromStream(() => new MemoryStream(ms.ToArray()));
        }

        [Obsolete]
        private async Task OpenCameraAsync()
        {
            var status = await Permissions.RequestAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
            {
                await Shell.Current.DisplayAlert(
                    "Permission required",
                    "Camera permission is needed to take a profile picture.",
                    "OK");
                return;
            }

            IsCameraVisible = true;
        }

        public async Task InitializeFrontCameraAsync(CameraView cameraView)
        {
            _availableCameras = await cameraView.GetAvailableCameras(CancellationToken.None);
            SelectedCamera = _availableCameras.FirstOrDefault(c => c.Position == CameraPosition.Front)
                              ?? _availableCameras.FirstOrDefault();
        }

        public void OnPhotoCaptured(Stream mediaStream)
        {
            using var ms = new MemoryStream();
            mediaStream.CopyTo(ms);
            Profile.PictureSource = ImageSource.FromStream(() => new MemoryStream(ms.ToArray()));
            IsCameraVisible = false;
        }

        private async Task SwitchCameraAsync()
        {
            if (_availableCameras is null || _availableCameras.Count < 2)
                return;

            var backCamera = _availableCameras.FirstOrDefault(c => c.Position == CameraPosition.Rear);
            var frontCamera = _availableCameras.FirstOrDefault(c => c.Position == CameraPosition.Front);
            if (SelectedCamera?.Position == CameraPosition.Front && backCamera != null)
            {
                SelectedCamera = backCamera;
            }
            else if (SelectedCamera?.Position == CameraPosition.Rear && frontCamera != null)
            {
                SelectedCamera = frontCamera;
            }
        }
    }
}