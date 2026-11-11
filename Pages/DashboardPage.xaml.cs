using ReservationSalles.ViewModels;

namespace ReservationSalles.Pages;

public partial class DashboardPage : ContentPage
{
    // Le ViewModel est fourni automatiquement (injection de dépendances, voir MauiProgram)
    public DashboardPage(DashboardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    // À chaque affichage : on relit la base pour actualiser les chiffres
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is DashboardViewModel viewModel)
        {
            await viewModel.ActualiserStatistiquesAsync();
        }
    }

    private async void OnListeClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//ListeSallesPage");
    }

    private async void OnReservationsClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//MesReservationsPage");
    }
}
