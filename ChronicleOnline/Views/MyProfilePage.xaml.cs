using ChronicleOnline.ViewModels;
using CommunityToolkit.Maui.Core;

namespace ChronicleOnline.Views
{
    public partial class MyProfilePage : ContentPage
    {
        private MyProfileViewModel ViewModel => (MyProfileViewModel)BindingContext;

        public MyProfilePage()
        {
            InitializeComponent();
            BindingContext = new MyProfileViewModel();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await ViewModel.InitializeFrontCameraAsync(ProfileCameraView);
        }

        [Obsolete]
        private async void OnCaptureClicked(object sender, EventArgs e)
        {
            try
            {
                await ProfileCameraView.CaptureImage(CancellationToken.None);
            }
            catch (Exception ex)
            {
                await DisplayAlert("Camera error", ex.Message, "OK");
            }
        }

        private void OnMediaCaptured(object? sender, MediaCapturedEventArgs e)
        {
            ViewModel.OnPhotoCaptured(e.Media);
        }
    }
}