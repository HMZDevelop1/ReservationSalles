using ReservationSalles.ViewModels;

namespace ReservationSalles.Pages;

public partial class ReservationPage : ContentPage
{
    private readonly ReservationViewModel _viewModel;

    public ReservationPage(ReservationViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;

        // Le Picker n'affiche que les plages encore libres (liste tenue à jour par le ViewModel)
        pickerHoraire.ItemsSource = _viewModel.PlagesDisponibles;

        // Quand la liste est recalculée, on remet la plage choisie (utile en modification)
        _viewModel.PlagesDisponibles.CollectionChanged += (_, _) =>
        {
            if (!string.IsNullOrEmpty(_viewModel.PlageHoraire)
                && _viewModel.PlagesDisponibles.Contains(_viewModel.PlageHoraire))
            {
                pickerHoraire.SelectedItem = _viewModel.PlageHoraire;
            }
        };

        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ReservationViewModel.PlageHoraire)
                && pickerHoraire.SelectedItem as string != _viewModel.PlageHoraire)
            {
                pickerHoraire.SelectedItem = string.IsNullOrEmpty(_viewModel.PlageHoraire)
                    ? null
                    : _viewModel.PlageHoraire;
            }
        };
    }

    // À chaque affichage : charge les salles, le matériel et (en modification) la réservation
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.ChargerAsync();
    }

    // Quand l'utilisateur choisit une plage, on la donne au ViewModel
    private void OnPlageChoisie(object? sender, EventArgs e)
    {
        if (pickerHoraire.SelectedItem is string plage)
        {
            _viewModel.PlageHoraire = plage;
        }
    }
}