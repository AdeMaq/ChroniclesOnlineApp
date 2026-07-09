using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
using ChronicleOnline.Resources.Languages;
using ChronicleOnline.Services;
using Microsoft.Maui.Handlers;
using ChronicleOnline.ViewModels;
using ChronicleOnline.Controls;

namespace ChronicleOnline
{
    public static class MauiProgram
    {

        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .UseMauiCommunityToolkitCamera()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                })
#if ANDROID
                .ConfigureMauiHandlers(handlers =>
                {
                    handlers.AddHandler(typeof(FaceGuideCameraView), typeof(FaceGuideCameraViewHandler));
                    handlers.AddHandler(typeof(FaceGuideCameraView1), typeof(FaceGuideCameraViewHandler1));
                })
#endif
                .RegisterViewModels();
                
            PickerHandler.Mapper.AppendToMapping("Borderless", (handler, view) =>
            {
#if ANDROID
                 handler.PlatformView.Background = null;
#endif
            });

            EntryHandler.Mapper.AppendToMapping("Borderless", (handler, view) =>
            {
#if ANDROID
                handler.PlatformView.SetBackgroundColor(Android.Graphics.Color.Transparent);
#endif
            });



#if DEBUG
        builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
        public static MauiAppBuilder RegisterViewModels(this MauiAppBuilder builder)
        {
            builder.Services.AddSingleton<LiveStatusViewModel>();
            builder.Services.AddSingleton<MyProfileViewModel>();

            return builder;
        }
    }
}
