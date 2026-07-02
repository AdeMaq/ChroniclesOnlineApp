using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using ChronicleOnline.Models;
using Microsoft.Maui.Controls;

namespace ChronicleOnline.ViewModels
{
    public class MyProfileViewModel : INotifyPropertyChanged
    {
        private bool _isPreviewVisible;
        private bool _isNameConfirmed;
        private ImageSource? _previewImageSource;
        private byte[]? _capturedBytes;

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public Profile Profile { get; } = new Profile();

        public bool IsPreviewVisible
        {
            get => _isPreviewVisible;
            set
            {
                if (_isPreviewVisible != value)
                { 
                    _isPreviewVisible = value; 
                    OnPropertyChanged(); 
                }
            }
        }

        public ImageSource? PreviewImageSource
        {
            get => _previewImageSource;
            set
            {
                if (_previewImageSource != value)
                { 
                    _previewImageSource = 
                        value; OnPropertyChanged(); 
                }
            }
        }

        public bool IsNameConfirmed
        {
            get => _isNameConfirmed;
            set 
            { 
                if (_isNameConfirmed != value) 
                { 
                    _isNameConfirmed = value; 
                    OnPropertyChanged(); 
                } 
            }
        }

        public ICommand UploadPictureCommand { get; }
        public ICommand OpenCameraCommand { get; }
        public ICommand UsePhotoCommand { get; }
        public ICommand RetakePictureCommand { get; }
        public ICommand CancelPreviewCommand { get; }
        public ICommand ConfirmNameCommand { get; }
        public ICommand EditNameCommand { get; }

        public MyProfileViewModel()
        {
            UploadPictureCommand = new Command(async () => await UploadPictureAsync());
            OpenCameraCommand = new Command(async () => await CapturePictureAsync());
            UsePhotoCommand = new Command(UsePhoto);
            RetakePictureCommand = new Command(async () => await CapturePictureAsync());
            CancelPreviewCommand = new Command(CancelPreview);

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

            await LoadCapturedResultAsync(result);
        }

        [Obsolete]
        private async Task CapturePictureAsync()
        {
            if (!MediaPicker.Default.IsCaptureSupported)
            {
                await Shell.Current.DisplayAlert("Not supported", "This device doesn't support photo capture.", "OK");
                return;
            }

            var status = await Permissions.RequestAsync<Permissions.Camera>();
            if (status != PermissionStatus.Granted)
            {
                await Shell.Current.DisplayAlert(
                    "Permission required",
                    "Camera permission is needed to take a profile picture.",
                    "OK");
                return;
            }

            var result = await MediaPicker.Default.CapturePhotoAsync();
            if (result is null)
            {
                IsPreviewVisible = false;
                return;
            }

            await LoadCapturedResultAsync(result);
        }

        private async Task LoadCapturedResultAsync(FileResult result)
        {
            using var stream = await result.OpenReadAsync();
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            _capturedBytes = ms.ToArray();

            PreviewImageSource = ImageSource.FromStream(() => new MemoryStream(_capturedBytes));
            IsPreviewVisible = true;
        }

        private void UsePhoto()
        {
            if (_capturedBytes is null)
                return;

            Profile.PictureSource = ImageSource.FromStream(() => new MemoryStream(_capturedBytes));
            IsPreviewVisible = false;
        }

        private void CancelPreview()
        {
            _capturedBytes = null;
            PreviewImageSource = null;
            IsPreviewVisible = false;
        }
    }
}