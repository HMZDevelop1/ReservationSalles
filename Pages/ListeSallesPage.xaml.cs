using ReservationSalles.ViewModels;

namespace ReservationSalles.Pages;

public partial class ListeSallesPage : ContentPage
{
    public ListeSallesPage(ListeSallesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    // À chaque affichage : on enlève la sélection précédente et on relit la base
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is ListeSallesViewModel viewModel)
        {
            viewModel.SalleSelectionnee = null;
            await viewModel.ChargerAsync();
        }
    }

    // Responsive : 1 colonne sur téléphone, 2 ou 3 sur tablette / en paysage / sur ordinateur
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        Responsive.AjusterColonnes(ListeSalles, width, 360);
    }
}
