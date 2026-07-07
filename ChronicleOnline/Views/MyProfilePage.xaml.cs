using ChronicleOnline.ViewModels;

namespace ChronicleOnline.Views
{
    public partial class MyProfilePage : ContentPage
    {
        public MyProfilePage()
        {
            InitializeComponent();
            BindingContext = new MyProfileViewModel();
        }
    }
}