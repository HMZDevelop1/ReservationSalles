using Microsoft.Extensions.Logging;
using Microsoft.Maui.Handlers;
using ReservationSalles.Pages;
using ReservationSalles.Services;
using ReservationSalles.ViewModels;

namespace ReservationSalles;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // La base SQLite est partagée par toute l'application (un seul exemplaire)
        builder.Services.AddSingleton<BaseSalles>();

        // Les ViewModels
        builder.Services.AddTransient<DashboardViewModel>();
        builder.Services.AddTransient<ListeSallesViewModel>();
        builder.Services.AddTransient<DetailSalleViewModel>();
        builder.Services.AddTransient<ReservationViewModel>();
        builder.Services.AddTransient<MesReservationsViewModel>();

        // Les pages (elles reçoivent leur ViewModel dans le constructeur)
        builder.Services.AddTransient<DashboardPage>();
        builder.Services.AddTransient<ListeSallesPage>();
        builder.Services.AddTransient<DetailSallePage>();
        builder.Services.AddTransient<ReservationPage>();
        builder.Services.AddTransient<MesReservationsPage>();

        // Permet de sélectionner (et copier) le texte des Label marqués ClassId="selectionnable"
        LabelHandler.Mapper.AppendToMapping("TexteSelectionnable", (handler, view) =>
        {
            if (view is not Label label || label.ClassId != "selectionnable")
            {
                return;
            }

#if WINDOWS
            if (handler.PlatformView is global::Microsoft.UI.Xaml.Controls.TextBlock texte)
            {
                texte.IsTextSelectionEnabled = true;
            }
#elif ANDROID
            if (handler.PlatformView is global::Android.Widget.TextView texte)
            {
                texte.SetTextIsSelectable(true);
            }
#endif
        });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
