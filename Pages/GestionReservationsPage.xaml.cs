using ReservationSalles.ViewModels;

namespace ReservationSalles.Pages;

public partial class GestionReservationsPage : ContentPage
{
    private readonly GestionReservationsViewModel _vm;

    public GestionReservationsPage(GestionReservationsViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.ChargerAsync();
    }

    // Responsive : une carte fait au moins 380 de large
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        Responsive.AjusterColonnes(ListeReservations, width, 380);
    }
}
