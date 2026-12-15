using ReservationSalles.Models;
using ReservationSalles.Services;
using System.Collections.ObjectModel;

namespace ReservationSalles.ViewModels;

/// <summary>
/// ViewModel pour la liste des salles.
/// Gère la sélection, la navigation et la recherche locale.
/// </summary>
public class ListeSallesViewModel : ViewModelBase
{
    private readonly BaseSalles _baseSalles;
    private readonly List<Salle> _toutesSalles = new();
    private Salle? _salleSelectionnee;
    private string _texteRecherche = string.Empty;

    /// <summary>
    /// Collection affichée après filtrage.
    /// </summary>
    public ObservableCollection<Salle> Salles { get; } = new();

    /// <summary>
    /// Texte saisi dans la barre de recherche.
    /// </summary>
    public string TexteRecherche
    {
        get => _texteRecherche;
        set
        {
            if (SetProperty(ref _texteRecherche, value ?? string.Empty))
            {
                AppliquerFiltre();
            }
        }
    }

    /// <summary>
    /// Salle actuellement sélectionnée par l'utilisateur.
    /// </summary>
    public Salle? SalleSelectionnee
    {
        get => _salleSelectionnee;
        set => SetProperty(ref _salleSelectionnee, value);
    }

    /// <summary>
    /// Commande pour afficher les détails de la salle sélectionnée.
    /// </summary>
    public RelaisCommande VoirDetailCommand { get; }

    /// <summary>
    /// Constructeur qui injecte le service d'accès à la base.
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
    /// Charge toutes les salles depuis la base puis applique le filtre courant.
    /// </summary>
    public async Task ChargerAsync()
    {
        var salles = await _baseSalles.ObtenirSallesAsync();

        _toutesSalles.Clear();
        foreach (var salle in salles)
        {
            _toutesSalles.Add(salle);
        }

        AppliquerFiltre();
    }

    /// <summary>
    /// Applique la recherche locale sur la liste complète sans modifier les données originelles.
    /// </summary>
    private void AppliquerFiltre()
    {
        var texteRecherche = _texteRecherche.Trim();

        var sallesAffichees = string.IsNullOrWhiteSpace(texteRecherche)
            ? _toutesSalles
            : _toutesSalles.Where(salle =>
                salle.Nom.Contains(texteRecherche, StringComparison.OrdinalIgnoreCase)).ToList();

        Salles.Clear();
        foreach (var salle in sallesAffichees)
        {
            Salles.Add(salle);
        }

        if (SalleSelectionnee is not null && !Salles.Contains(SalleSelectionnee))
        {
            SalleSelectionnee = null;
        }
    }

    /// <summary>
    /// Navigue vers la page de détail de la salle sélectionnée.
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
    /// Appelé lors de la sélection d'une salle.
    /// Met à jour l'état de la commande VoirDetailCommand.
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
