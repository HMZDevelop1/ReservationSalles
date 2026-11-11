using ReservationSalles.Models;
using ReservationSalles.Services;
using System.Collections.ObjectModel;

namespace ReservationSalles.ViewModels;

/// <summary>
/// ViewModel pour la liste des salles
/// Permet la sélection d'une salle et la navigation vers ses détails
/// </summary>
public class ListeSallesViewModel : ViewModelBase
{
    private readonly BaseSalles _baseSalles;
    private Salle? _salleSelectionnee;

    /// <summary>
    /// Collection de toutes les salles (remplie depuis la base)
    /// </summary>
    public ObservableCollection<Salle> Salles { get; } = new();

    /// <summary>
    /// Salle actuellement sélectionnée par l'utilisateur
    /// </summary>
    public Salle? SalleSelectionnee
    {
        get => _salleSelectionnee;
        set => SetProperty(ref _salleSelectionnee, value);
    }

    /// <summary>
    /// Commande pour afficher les détails de la salle sélectionnée
    /// </summary>
    public RelaisCommande VoirDetailCommand { get; }

    /// <summary>
    /// Constructeur qui injecte le service d'accès à la base
    /// </summary>
    /// <param name="baseSalles">Service d'accès à la base SQLite</param>
    public ListeSallesViewModel(BaseSalles baseSalles)
    {
        _baseSalles = baseSalles ?? throw new ArgumentNullException(nameof(baseSalles));

        VoirDetailCommand = new RelaisCommande(
            execute: _ => ExecuterVoirDetail(),
            canExecute: _ => SalleSelectionnee is not null
        );
    }

    /// <summary>
    /// Charge les salles depuis la base dans la collection affichée
    /// </summary>
    public async Task ChargerAsync()
    {
        var salles = await _baseSalles.ObtenirSallesAsync();

        Salles.Clear();
        foreach (var salle in salles)
        {
            Salles.Add(salle);
        }
    }

    /// <summary>
    /// Navigue vers la page de détail de la salle sélectionnée
    /// </summary>
    private async void ExecuterVoirDetail()
    {
        if (SalleSelectionnee is null)
            return;

        try
        {
            await Shell.Current.GoToAsync(
                "DetailSallePage",
                new Dictionary<string, object>
                {
                    ["Salle"] = SalleSelectionnee
                });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erreur lors de la navigation: {ex.Message}");
        }
    }

    /// <summary>
    /// Appelé lors de la sélection d'une salle
    /// Met à jour l'état de la commande VoirDetailCommand
    /// </summary>
    protected override void OnPropertyChanged(string propertyName = "")
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName == nameof(SalleSelectionnee))
        {
            VoirDetailCommand.RaiseCanExecuteChanged();
        }
    }
}
