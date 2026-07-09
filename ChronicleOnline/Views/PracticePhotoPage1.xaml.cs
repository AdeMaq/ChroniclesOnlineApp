using ChronicleOnline.ViewModels;

namespace ChronicleOnline.Views;

public partial class PracticePhotoPage1 : ContentPage
{
    public PracticePhotoPage1()
    {
        InitializeComponent();
    }

    [Obsolete]
    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is PracticePhotoViewModel1 viewModel)
        {
            viewModel.AttachFaceCamera(FaceCamera);
            UpdateDimensions(viewModel);
            CameraContainer.SizeChanged += OnContainerSizeChanged;
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        CameraContainer.SizeChanged -= OnContainerSizeChanged;
    }

    private void OnContainerSizeChanged(object? sender, EventArgs e)
    {
        if (BindingContext is PracticePhotoViewModel1 viewModel)
        {
            UpdateDimensions(viewModel);
        }
    }

    private void UpdateDimensions(PracticePhotoViewModel1 viewModel)
    {
        if (CameraContainer.Width > 0)
        {
            viewModel.ViewWidth = (float)CameraContainer.Width;
            viewModel.ViewHeight = (float)CameraContainer.Height;
        }
    }
}