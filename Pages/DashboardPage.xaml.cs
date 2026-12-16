using ReservationSalles.ViewModels;

namespace ReservationSalles.Pages;

public partial class DashboardPage : ContentPage
{
    private readonly RingDrawable _anneau = new();

    // Le ViewModel est fourni automatiquement (injection de dépendances, voir MauiProgram)
    public DashboardPage(DashboardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        AnneauView.Drawable = _anneau;
    }

    // À chaque affichage : on relit la base pour actualiser les chiffres
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is DashboardViewModel viewModel)
        {
            await viewModel.ActualiserStatistiquesAsync();

            _anneau.Ratio = viewModel.TauxOccupation / 100f;
            AnneauView.Invalidate();
        }
    }

    private async void OnListeClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//ListeSallesPage");
    }

    private async void OnReservationsClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//GestionReservationsPage");
    }
}
