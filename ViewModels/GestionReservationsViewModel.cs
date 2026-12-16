using System.Collections.ObjectModel;
using System.Windows.Input;
using ReservationSalles.Models;
using ReservationSalles.Services;

namespace ReservationSalles.ViewModels;

/// <summary>
/// Écran « Gestion des réservations » : recherche, filtres, onglets Salles / Matériel,
/// regroupement des séries, actions rapides (statut, paiement, documents, convention, EDL) et pagination.
/// </summary>
public class GestionReservationsViewModel : BaseViewModel
{
    private const string ActionApprouver = "✓ Approuver";
    private const string ActionRefuser = "✕ Refuser";
    private const string ActionAttente = "⏳ Remettre en attente";
    private const string ActionSupprimer = "Supprimer";
    private const string ActionAfficher = "👁 Afficher le détail";
    private const string ActionModifier = "✏️ Modifier";
    private static readonly int[] TaillesPossibles = { 5, 10, 20 };

    private readonly BaseSalles _base;
    private readonly HashSet<string> _seriesOuvertes = new();
    private List<Reservation> _toutes = new();
    private Dictionary<int, Salle> _salles = new();
    private Dictionary<int, Materiel> _materiels = new();

    private bool _estModeSalles = true;
    private string _recherche = string.Empty;
    private bool _filtresVisibles;
    private int _filtreStatutIndex;
    private int _filtrePaiementIndex;
    private bool _grouperSeries = true;
    private int _taillePageIndex = 1;
    private int _pageCourante = 1;
    private int _nbPages = 1;
    private string _resultatsTexte = string.Empty;
    private ObservableCollection<ElementListe> _elements = new();
    private ObservableCollection<PageBouton> _pagesBoutons = new();

    public GestionReservationsViewModel(BaseSalles baseSalles)
    {
        _base = baseSalles;
        ModeSallesCommand = new Command(() => ChangerMode(true));
        ModeMaterielCommand = new Command(() => ChangerMode(false));
        BasculerFiltresCommand = new Command(() => FiltresVisibles = !FiltresVisibles);
        ReinitialiserFiltresCommand = new Command(ReinitialiserFiltres);
        NouvelleReservationCommand = new Command(async () => await Shell.Current.GoToAsync("ReservationPage"));
        PagePrecedenteCommand = new Command(() => AllerALaPage(_pageCourante - 1), () => _pageCourante > 1);
        PageSuivanteCommand = new Command(() => AllerALaPage(_pageCourante + 1), () => _pageCourante < _nbPages);
    }

    // ---------- Commandes ----------

    public ICommand ModeSallesCommand { get; }

    public ICommand ModeMaterielCommand { get; }

    public ICommand BasculerFiltresCommand { get; }

    public ICommand ReinitialiserFiltresCommand { get; }

    public ICommand NouvelleReservationCommand { get; }

    public Command PagePrecedenteCommand { get; }

    public Command PageSuivanteCommand { get; }

    // ---------- Listes pour les Picker ----------

    public List<string> FiltresStatut { get; } = new() { "Tous les statuts", Statuts.EnAttente, Statuts.Approuvee, Statuts.Refusee };

    public List<string> FiltresPaiement { get; } = new() { "Tous les paiements", "Payées", "Non payées" };

    public List<string> TaillesPage { get; } = new() { "5", "10", "20" };

    // ---------- Onglets Salles / Matériel ----------

    public Color FondSalles => _estModeSalles ? Colors.White : Colors.Transparent;

    public Color TexteSalles => _estModeSalles ? Couleurs.TexteFonce : Couleurs.TexteDiscret;

    public Color FondMateriel => _estModeSalles ? Colors.Transparent : Colors.White;

    public Color TexteMateriel => _estModeSalles ? Couleurs.TexteDiscret : Couleurs.TexteFonce;

    // ---------- Recherche et filtres ----------

    public string Recherche
    {
        get => _recherche;
        set
        {
            if (SetProperty(ref _recherche, value ?? string.Empty))
            {
                Rafraichir(true);
            }
        }
    }

    public bool FiltresVisibles
    {
        get => _filtresVisibles;
        set
        {
            if (SetProperty(ref _filtresVisibles, value))
            {
                OnPropertyChanged(nameof(FiltresBoutonTexte));
            }
        }
    }

    private int NbFiltresActifs => (_filtreStatutIndex > 0 ? 1 : 0) + (_filtrePaiementIndex > 0 ? 1 : 0);

    public string FiltresBoutonTexte =>
        (NbFiltresActifs > 0 ? $"Filtres ({NbFiltresActifs})" : "Filtres") + (FiltresVisibles ? " ▴" : " ▾");

    public int FiltreStatutIndex
    {
        get => _filtreStatutIndex;
        set
        {
            if (SetProperty(ref _filtreStatutIndex, value))
            {
                OnPropertyChanged(nameof(FiltresBoutonTexte));
                Rafraichir(true);
            }
        }
    }

    public int FiltrePaiementIndex
    {
        get => _filtrePaiementIndex;
        set
        {
            if (SetProperty(ref _filtrePaiementIndex, value))
            {
                OnPropertyChanged(nameof(FiltresBoutonTexte));
                Rafraichir(true);
            }
        }
    }

    public bool GrouperSeries
    {
        get => _grouperSeries;
        set
        {
            if (SetProperty(ref _grouperSeries, value))
            {
                Rafraichir(true);
            }
        }
    }

    // ---------- Liste et pagination ----------

    public ObservableCollection<ElementListe> Elements
    {
        get => _elements;
        set => SetProperty(ref _elements, value);
    }

    public ObservableCollection<PageBouton> PagesBoutons
    {
        get => _pagesBoutons;
        set => SetProperty(ref _pagesBoutons, value);
    }

    public string ResultatsTexte
    {
        get => _resultatsTexte;
        set => SetProperty(ref _resultatsTexte, value);
    }

    public int TaillePageIndex
    {
        get => _taillePageIndex;
        set
        {
            if (SetProperty(ref _taillePageIndex, value))
            {
                Rafraichir(true);
            }
        }
    }

    // ---------- Chargement ----------

    public async Task ChargerAsync()
    {
        if (EstOccupe)
        {
            return;
        }

        EstOccupe = true;
        try
        {
            _salles = (await _base.ObtenirSallesAsync()).ToDictionary(s => s.Id);
            _materiels = (await _base.ObtenirMaterielsAsync()).ToDictionary(m => m.Id);
            _toutes = await _base.ObtenirReservationsAsync();
            Rafraichir(false);
        }
        catch (Exception ex)
        {
            await AlerteAsync("Erreur", "Impossible de charger les réservations : " + ex.Message);
        }
        finally
        {
            EstOccupe = false;
        }
    }

    private string NomSalle(int id) => _salles.TryGetValue(id, out var s) ? s.Nom : "Salle inconnue";

    private Materiel? TrouverMateriel(int id) => id > 0 && _materiels.TryGetValue(id, out var m) ? m : null;

    private static bool Contient(string? source, string texte) =>
        !string.IsNullOrEmpty(source) && source.Contains(texte, StringComparison.OrdinalIgnoreCase);

    /// <summary>Applique filtres, regroupement et pagination, puis reconstruit la liste affichée.</summary>
    private void Rafraichir(bool revenirPage1)
    {
        if (revenirPage1)
        {
            _pageCourante = 1;
        }

        IEnumerable<Reservation> requete = _toutes;

        if (!_estModeSalles)
        {
            requete = requete.Where(r => r.MaterielId > 0);
        }

        string texte = _recherche.Trim();
        if (texte.Length > 0)
        {
            requete = requete.Where(r =>
                Contient(r.NomUtilisateur, texte)
                || Contient(r.Email, texte)
                || Contient(NomSalle(r.SalleId), texte)
                || Contient(TrouverMateriel(r.MaterielId)?.Nom, texte));
        }

        if (_filtreStatutIndex > 0 && _filtreStatutIndex < FiltresStatut.Count)
        {
            string statut = FiltresStatut[_filtreStatutIndex];
            requete = requete.Where(r => Statuts.Normaliser(r.Statut) == statut);
        }

        if (_filtrePaiementIndex == 1)
        {
            requete = requete.Where(r => r.EstPayee);
        }
        else if (_filtrePaiementIndex == 2)
        {
            requete = requete.Where(r => !r.EstPayee);
        }

        var liste = requete
            .OrderByDescending(r => r.DateReservation)
            .ThenBy(r => r.PlageHoraire)
            .ToList();

        // Chaque « entrée » = une réservation seule, ou toutes les réservations d'une série.
        var entrees = new List<List<Reservation>>();
        var parSerie = new Dictionary<string, List<Reservation>>();
        foreach (var r in liste)
        {
            if (_grouperSeries && !string.IsNullOrEmpty(r.SerieId))
            {
                if (parSerie.TryGetValue(r.SerieId, out var groupe))
                {
                    groupe.Add(r);
                    continue;
                }

                groupe = new List<Reservation> { r };
                parSerie[r.SerieId] = groupe;
                entrees.Add(groupe);
            }
            else
            {
                entrees.Add(new List<Reservation> { r });
            }
        }

        int taille = TaillesPossibles[Math.Clamp(_taillePageIndex, 0, TaillesPossibles.Length - 1)];
        _nbPages = Math.Max(1, (int)Math.Ceiling(entrees.Count / (double)taille));
        _pageCourante = Math.Clamp(_pageCourante, 1, _nbPages);
        bool modeMateriel = !_estModeSalles;

        var elements = new ObservableCollection<ElementListe>();
        foreach (var groupe in entrees.Skip((_pageCourante - 1) * taille).Take(taille))
        {
            if (groupe.Count > 1)
            {
                var occurrences = groupe.OrderBy(r => r.DateReservation).ToList();
                string serieId = occurrences[0].SerieId!;
                bool ouverte = _seriesOuvertes.Contains(serieId);
                elements.Add(new LigneSerieViewModel(serieId, occurrences, NomSalle(occurrences[0].SalleId), ouverte, this));
                if (ouverte)
                {
                    foreach (var r in occurrences)
                    {
                        elements.Add(new LigneReservationViewModel(r, NomSalle(r.SalleId), TrouverMateriel(r.MaterielId), modeMateriel, true, this));
                    }
                }
            }
            else
            {
                var r = groupe[0];
                elements.Add(new LigneReservationViewModel(r, NomSalle(r.SalleId), TrouverMateriel(r.MaterielId), modeMateriel, false, this));
            }
        }

        Elements = elements;
        string libelle = liste.Count <= 1 ? "résultat" : "résultats";
        ResultatsTexte = $"{liste.Count} {libelle} · page {_pageCourante}/{_nbPages}";
        ConstruirePagination();
    }

    private void ConstruirePagination()
    {
        int debut = Math.Max(1, _pageCourante - 2);
        int fin = Math.Min(_nbPages, debut + 4);
        debut = Math.Max(1, fin - 4);

        var boutons = new ObservableCollection<PageBouton>();
        for (int n = debut; n <= fin; n++)
        {
            int numero = n;
            boutons.Add(new PageBouton(numero, numero == _pageCourante, new Command(() => AllerALaPage(numero))));
        }

        PagesBoutons = boutons;
        PagePrecedenteCommand.ChangeCanExecute();
        PageSuivanteCommand.ChangeCanExecute();
    }

    private void AllerALaPage(int numero)
    {
        if (numero < 1 || numero > _nbPages || numero == _pageCourante)
        {
            return;
        }

        _pageCourante = numero;
        Rafraichir(false);
    }

    private void ChangerMode(bool salles)
    {
        if (_estModeSalles == salles)
        {
            return;
        }

        _estModeSalles = salles;
        OnPropertyChanged(nameof(FondSalles));
        OnPropertyChanged(nameof(TexteSalles));
        OnPropertyChanged(nameof(FondMateriel));
        OnPropertyChanged(nameof(TexteMateriel));
        Rafraichir(true);
    }

    private void ReinitialiserFiltres()
    {
        _filtreStatutIndex = 0;
        _filtrePaiementIndex = 0;
        _recherche = string.Empty;
        OnPropertyChanged(nameof(FiltreStatutIndex));
        OnPropertyChanged(nameof(FiltrePaiementIndex));
        OnPropertyChanged(nameof(Recherche));
        OnPropertyChanged(nameof(FiltresBoutonTexte));
        Rafraichir(true);
    }

    // ---------- Actions sur une réservation ----------

    internal async Task ChangerStatutAsync(LigneReservationViewModel ligne)
    {
        var r = ligne.Reservation;
        string? choix = await Shell.Current.DisplayActionSheetAsync(
            $"Réservation de {r.NomUtilisateur}", "Annuler", ActionSupprimer,
            ActionApprouver, ActionRefuser, ActionAttente, ActionAfficher, ActionModifier);

        switch (choix)
        {
            case ActionAfficher:
                await AfficherDetailAsync(ligne);
                return;
            case ActionModifier:
                await Shell.Current.GoToAsync($"ReservationPage?ReservationId={r.Id}");
                return;
            case ActionApprouver:
                r.Statut = Statuts.Approuvee;
                break;
            case ActionRefuser:
                r.Statut = Statuts.Refusee;
                break;
            case ActionAttente:
                r.Statut = Statuts.EnAttente;
                break;
            case ActionSupprimer:
                await SupprimerAsync(r);
                return;
            default:
                return;
        }

        await EnregistrerAsync(ligne);
    }

    private static async Task AfficherDetailAsync(LigneReservationViewModel ligne)
    {
        var r = ligne.Reservation;
        string message =
            $"Salle : {r.NomSalle}\n" +
            $"Date : {r.TexteDate}\n" +
            $"Plage horaire : {r.PlageHoraire}\n" +
            $"Réservé par : {r.NomUtilisateur}\n" +
            $"Courriel : {(string.IsNullOrWhiteSpace(r.Email) ? "—" : r.Email)}\n" +
            $"Statut : {Statuts.Normaliser(r.Statut)}\n" +
            $"Montant : {Formats.Argent(r.Montant)} ({(r.EstPayee ? "payé" : "à payer")})\n" +
            $"Convention : {Conventions.Normaliser(r.StatutConvention)}";
        await AlerteAsync("Détail de la réservation", message);
    }

    internal async Task BasculerPaiementAsync(LigneReservationViewModel ligne)
    {
        var r = ligne.Reservation;
        string action = r.EstPayee ? "Marquer comme non payée" : $"Marquer comme payée ({Formats.Argent(r.Montant)})";
        string? choix = await Shell.Current.DisplayActionSheetAsync("Paiement", "Annuler", null, action);
        if (choix != action)
        {
            return;
        }

        r.EstPayee = !r.EstPayee;
        await EnregistrerAsync(ligne);
    }

    internal async Task GererDocumentsAsync(LigneReservationViewModel ligne)
    {
        var r = ligne.Reservation;
        const string ajouter = "Ajouter un document";
        const string retirer = "Retirer un document";
        string[] options = r.NbDocuments > 0 ? new[] { ajouter, retirer } : new[] { ajouter };
        string? choix = await Shell.Current.DisplayActionSheetAsync($"Documents ({r.NbDocuments})", "Annuler", null, options);

        if (choix == ajouter)
        {
            r.NbDocuments++;
        }
        else if (choix == retirer && r.NbDocuments > 0)
        {
            r.NbDocuments--;
        }
        else
        {
            return;
        }

        await EnregistrerAsync(ligne);
    }

    internal async Task ChangerConventionAsync(LigneReservationViewModel ligne)
    {
        var r = ligne.Reservation;
        string? choix = await Shell.Current.DisplayActionSheetAsync("Étape de la convention", "Annuler", null, Conventions.Toutes);
        if (string.IsNullOrEmpty(choix) || !Conventions.Toutes.Contains(choix))
        {
            return;
        }

        r.StatutConvention = choix;
        await EnregistrerAsync(ligne);
    }

    internal async Task BasculerEdlAsync(LigneReservationViewModel ligne)
    {
        ligne.Reservation.EdlEntreeFait = !ligne.Reservation.EdlEntreeFait;
        await EnregistrerAsync(ligne);
    }

    private async Task EnregistrerAsync(LigneReservationViewModel ligne)
    {
        try
        {
            await _base.ModifierReservationAsync(ligne.Reservation);
        }
        catch (Exception ex)
        {
            await AlerteAsync("Erreur", ex.Message);
            return;
        }

        // Si un filtre est actif, la ligne peut ne plus correspondre : on reconstruit la page.
        if (NbFiltresActifs > 0)
        {
            Rafraichir(false);
            return;
        }

        ligne.Notifier();
        foreach (var serie in Elements.OfType<LigneSerieViewModel>())
        {
            if (serie.SerieId == ligne.Reservation.SerieId)
            {
                serie.Notifier();
            }
        }
    }

    private async Task SupprimerAsync(Reservation r)
    {
        bool confirmer = await Shell.Current.DisplayAlertAsync(
            "Supprimer", $"Supprimer définitivement la réservation de {r.NomUtilisateur} ?", "Supprimer", "Annuler");
        if (!confirmer)
        {
            return;
        }

        await _base.SupprimerReservationAsync(r);
        _toutes.Remove(r);
        Rafraichir(false);
    }

    // ---------- Actions sur une série ----------

    internal async Task ChangerStatutSerieAsync(LigneSerieViewModel serie, string statut)
    {
        if (statut == Statuts.Refusee)
        {
            bool confirmer = await Shell.Current.DisplayAlertAsync(
                "Tout refuser", $"Refuser les {serie.Reservations.Count} réservations de cette série ?", "Refuser", "Annuler");
            if (!confirmer)
            {
                return;
            }
        }

        foreach (var r in serie.Reservations)
        {
            r.Statut = statut;
            await _base.ModifierReservationAsync(r);
        }

        Rafraichir(false);
    }

    internal void BasculerSerie(LigneSerieViewModel serie)
    {
        if (!_seriesOuvertes.Remove(serie.SerieId))
        {
            _seriesOuvertes.Add(serie.SerieId);
        }

        Rafraichir(false);
    }
}

/// <summary>Bouton de numéro de page.</summary>
public class PageBouton
{
    public PageBouton(int numero, bool estCourante, ICommand commande)
    {
        Texte = numero.ToString();
        Fond = estCourante ? Couleurs.Principale : Colors.White;
        CouleurTexte = estCourante ? Colors.White : Couleurs.TexteFonce;
        Command = commande;
    }

    public string Texte { get; }

    public Color Fond { get; }

    public Color CouleurTexte { get; }

    public ICommand Command { get; }
}
