using System.Collections.ObjectModel;
using ReservationSalles.Models;
using ReservationSalles.Services;

namespace ReservationSalles.ViewModels;

/// <summary>
/// Liste des salles : on touche une salle, puis « Voir les détails ».
/// Phase 2 : recherche et filtre « disponibles seulement ».
/// </summary>
public class ListeSallesViewModel : BaseViewModel
{
    private readonly BaseSalles _base;
    private List<Salle> _toutesLesSalles = new();
    private ObservableCollection<Salle> _salles = new();
    private Salle? _salleSelectionnee;
    private string _texteRecherche = string.Empty;
    private bool _disponiblesSeulement;
    private string _resultatsTexte = string.Empty;

    public ListeSallesViewModel(BaseSalles baseSalles)
    {
        _base = baseSalles;
        VoirDetailCommand = new Command(async () => await VoirDetailAsync(), () => SalleSelectionnee is not null);
    }

    /// <summary>Actif seulement quand une salle est sélectionnée</summary>
    public Command VoirDetailCommand { get; }

    public ObservableCollection<Salle> Salles
    {
        get => _salles;
        set => SetProperty(ref _salles, value);
    }

    public Salle? SalleSelectionnee
    {
        get => _salleSelectionnee;
        set
        {
            if (SetProperty(ref _salleSelectionnee, value))
            {
                VoirDetailCommand.ChangeCanExecute();
            }
        }
    }

    public string TexteRecherche
    {
        get => _texteRecherche;
        set
        {
            if (SetProperty(ref _texteRecherche, value ?? string.Empty))
            {
                Filtrer();
            }
        }
    }

    public bool DisponiblesSeulement
    {
        get => _disponiblesSeulement;
        set
        {
            if (SetProperty(ref _disponiblesSeulement, value))
            {
                Filtrer();
            }
        }
    }

    public string ResultatsTexte
    {
        get => _resultatsTexte;
        set => SetProperty(ref _resultatsTexte, value);
    }

    /// <summary>
    /// Relit les salles dans la base
    /// </summary>
    public async Task ChargerAsync()
    {
        try
        {
            _toutesLesSalles = await _base.ObtenirSallesAsync();
            Filtrer();
        }
        catch (Exception ex)
        {
            await AlerteAsync("Erreur", "Impossible de charger les salles : " + ex.Message);
        }
    }

    private void Filtrer()
    {
        string texte = TexteRecherche.Trim();
        var resultat = _toutesLesSalles.Where(s =>
            (!DisponiblesSeulement || s.EstDisponible)
            && (texte.Length == 0
                || s.Nom.Contains(texte, StringComparison.OrdinalIgnoreCase)
                || (s.Localisation ?? string.Empty).Contains(texte, StringComparison.OrdinalIgnoreCase)
                || (s.EquipementsTexteBrut ?? string.Empty).Contains(texte, StringComparison.OrdinalIgnoreCase)));

        SalleSelectionnee = null;
        Salles = new ObservableCollection<Salle>(resultat);
        ResultatsTexte = Salles.Count <= 1 ? $"{Salles.Count} salle" : $"{Salles.Count} salles";
    }

    private async Task VoirDetailAsync()
    {
        if (SalleSelectionnee is null)
        {
            return;
        }

        await Shell.Current.GoToAsync($"DetailSallePage?SalleId={SalleSelectionnee.Id}");
    }
}
