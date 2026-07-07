using ChronicleOnline.ViewModels;

namespace ChronicleOnline.Views
{
    public partial class MyPhotoPage : ContentPage
    {
        private MyPhotoViewModel ViewModel => (MyPhotoViewModel)BindingContext;

        public MyPhotoPage()
        {
            InitializeComponent();
            BindingContext = new MyPhotoViewModel();
            ViewModel.AttachFaceCamera(FaceCamera);
        }
    }
}
