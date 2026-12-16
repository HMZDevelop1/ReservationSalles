using System.Windows.Input;
using ReservationSalles.Models;
using ReservationSalles.Services;

namespace ReservationSalles.ViewModels;

/// <summary>
/// Tableau de bord : chiffres clés, prochaine réservation, dernières réservations, taux d'occupation
/// et (phase 2) suivi des demandes : en attente, montants, conventions.
/// </summary>
public class DashboardViewModel : BaseViewModel
{
    private static readonly Color[] CouleursAvatar =
    {
        Color.FromArgb("#2F2F85"), Color.FromArgb("#FF8A1F"), Color.FromArgb("#25C1D6"),
        Color.FromArgb("#A855F7"), Color.FromArgb("#00C853"), Color.FromArgb("#F78FC2"),
    };

    private readonly BaseSalles _base;
    private int _nombreSallesDisponibles;
    private int _nombreTotalSalles;
    private int _nombreReservations;
    private int _reservationsAVenir;
    private int _tauxOccupation;
    private string _prochaineSalle = "Aucune";
    private string _prochaineDetail = "Aucune réservation à venir";
    private List<ReservationAffichage> _dernieresReservations = new();
    private int _nombreEnAttente;
    private int _nombreApprouvees;
    private int _nombreConventionsAFinaliser;
    private string _montantEncaisse = Formats.Argent(0);
    private string _montantARecevoir = Formats.Argent(0);

    public DashboardViewModel(BaseSalles baseSalles)
    {
        _base = baseSalles;
        DemoCommand = new Command(async () => await AjouterDemoAsync());
        GestionCommand = new Command(async () => await Shell.Current.GoToAsync("//GestionReservationsPage"));
    }

    public ICommand DemoCommand { get; }

    public ICommand GestionCommand { get; }

    public int NombreSallesDisponibles { get => _nombreSallesDisponibles; set => SetProperty(ref _nombreSallesDisponibles, value); }

    public int NombreTotalSalles { get => _nombreTotalSalles; set => SetProperty(ref _nombreTotalSalles, value); }

    public int NombreReservations { get => _nombreReservations; set => SetProperty(ref _nombreReservations, value); }

    public int ReservationsAVenir { get => _reservationsAVenir; set => SetProperty(ref _reservationsAVenir, value); }

    /// <summary>Pourcentage des salles occupées aujourd'hui (indisponibles ou réservées)</summary>
    public int TauxOccupation { get => _tauxOccupation; set => SetProperty(ref _tauxOccupation, value); }

    public string ProchaineSalle { get => _prochaineSalle; set => SetProperty(ref _prochaineSalle, value); }

    public string ProchaineDetail { get => _prochaineDetail; set => SetProperty(ref _prochaineDetail, value); }

    public List<ReservationAffichage> DernieresReservations
    {
        get => _dernieresReservations;
        set => SetProperty(ref _dernieresReservations, value);
    }

    // ----- Phase 2 -----

    public int NombreEnAttente { get => _nombreEnAttente; set => SetProperty(ref _nombreEnAttente, value); }

    public int NombreApprouvees { get => _nombreApprouvees; set => SetProperty(ref _nombreApprouvees, value); }

    public int NombreConventionsAFinaliser { get => _nombreConventionsAFinaliser; set => SetProperty(ref _nombreConventionsAFinaliser, value); }

    public string MontantEncaisse { get => _montantEncaisse; set => SetProperty(ref _montantEncaisse, value); }

    public string MontantARecevoir { get => _montantARecevoir; set => SetProperty(ref _montantARecevoir, value); }

    /// <summary>
    /// Relit la base et recalcule tous les chiffres
    /// </summary>
    public async Task ActualiserStatistiquesAsync()
    {
        if (EstOccupe)
        {
            return;
        }

        EstOccupe = true;
        try
        {
            var salles = await _base.ObtenirSallesAsync();
            var reservations = await _base.ObtenirReservationsAsync();
            var actives = reservations.Where(r => Statuts.Normaliser(r.Statut) != Statuts.Refusee).ToList();
            var aVenir = actives.Where(r => r.DateReservation.Date >= DateTime.Today).ToList();

            NombreTotalSalles = salles.Count;
            NombreSallesDisponibles = salles.Count(s => s.EstDisponible);
            NombreReservations = reservations.Count;
            ReservationsAVenir = aVenir.Count;

            // Une salle est occupée aujourd'hui si elle est indisponible ou réservée aujourd'hui
            var reserveesAujourdhui = actives
                .Where(r => r.DateReservation.Date == DateTime.Today)
                .Select(r => r.SalleId)
                .ToHashSet();
            int occupees = salles.Count(s => !s.EstDisponible || reserveesAujourdhui.Contains(s.Id));
            TauxOccupation = salles.Count == 0 ? 0 : (int)Math.Round(100.0 * occupees / salles.Count);

            var prochaine = aVenir.OrderBy(r => r.DateReservation.Date).ThenBy(r => r.PlageHoraire).FirstOrDefault();
            ProchaineSalle = prochaine?.NomSalle ?? "Aucune";
            ProchaineDetail = prochaine is null
                ? "Aucune réservation à venir"
                : $"{Formats.Date(prochaine.DateReservation)} · {prochaine.PlageHoraire}";

            // Les 5 dernières réservations créées (Id le plus grand = la plus récente)
            DernieresReservations = reservations
                .OrderByDescending(r => r.Id)
                .Take(5)
                .Select(r => new ReservationAffichage(r, CouleursAvatar[r.Id % CouleursAvatar.Length]))
                .ToList();

            NombreEnAttente = reservations.Count(r => Statuts.Normaliser(r.Statut) == Statuts.EnAttente);
            NombreApprouvees = reservations.Count(r => r.Statut == Statuts.Approuvee);
            NombreConventionsAFinaliser = reservations.Count(r =>
                r.Statut == Statuts.Approuvee && Conventions.Normaliser(r.StatutConvention) != Conventions.Signee);
            MontantEncaisse = Formats.Argent(reservations.Where(r => r.EstPayee).Sum(r => r.Montant));
            MontantARecevoir = Formats.Argent(actives.Where(r => !r.EstPayee).Sum(r => r.Montant));
        }
        catch (Exception ex)
        {
            await AlerteAsync("Erreur", "Impossible de charger le tableau de bord : " + ex.Message);
        }
        finally
        {
            EstOccupe = false;
        }
    }

    private async Task AjouterDemoAsync()
    {
        bool confirmer = await Shell.Current.DisplayAlertAsync(
            "Données de démonstration",
            "Ajouter une vingtaine de réservations fictives pour tester les filtres et la pagination ?",
            "Ajouter",
            "Annuler");
        if (!confirmer)
        {
            return;
        }

        int nombre = await _base.AjouterDonneesDemoAsync();
        await AlerteAsync("Terminé", $"{nombre} réservations ajoutées.");
        await ActualiserStatistiquesAsync();
    }
}

/// <summary>
/// Une ligne de la carte « Dernières réservations » (pastille + salle + date)
/// </summary>
public class ReservationAffichage
{
    public ReservationAffichage(Reservation reservation, Color couleur)
    {
        Salle = reservation.NomSalle;
        Utilisateur = reservation.NomUtilisateur;
        Initiale = string.IsNullOrWhiteSpace(reservation.NomUtilisateur)
            ? "?"
            : reservation.NomUtilisateur.Trim()[..1].ToUpperInvariant();
        Date = reservation.TexteDate;
        Plage = reservation.PlageHoraire;
        Couleur = couleur;
        Statut = Statuts.Normaliser(reservation.Statut);
        CouleurStatut = Couleurs.TexteStatut(reservation.Statut);
    }

    public string Salle { get; }

    public string Utilisateur { get; }

    public string Initiale { get; }

    public string Date { get; }

    public string Plage { get; }

    public Color Couleur { get; }

    public string Statut { get; }

    public Color CouleurStatut { get; }
}
