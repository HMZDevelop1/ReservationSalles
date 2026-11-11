using ReservationSalles.ViewModels;

namespace ReservationSalles.Pages;

public partial class MesReservationsPage : ContentPage
{
    public MesReservationsPage(MesReservationsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    // À chaque affichage : on enlève la sélection précédente et on relit la base
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is MesReservationsViewModel viewModel)
        {
            viewModel.ReservationSelectionnee = null;
            await viewModel.ChargerAsync();
        }
    }
}
