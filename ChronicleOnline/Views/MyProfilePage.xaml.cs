using ChronicleOnline.ViewModels;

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
    }
}