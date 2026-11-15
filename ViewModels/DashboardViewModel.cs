using System.Collections.ObjectModel;
using System.Globalization;
using ReservationSalles.Services;

namespace ReservationSalles.ViewModels;

/// <summary>
/// Une ligne de la liste « Dernières réservations » (déjà mise en forme pour l'affichage)
/// </summary>
public record ReservationAffichage(
    string Salle, string Utilisateur, string Date, string Plage, string Initiale, Color Couleur);

/// <summary>
/// ViewModel pour le tableau de bord (Dashboard)
/// Affiche les statistiques relatives aux salles et réservations
/// </summary>
public class DashboardViewModel : ViewModelBase
{
    private static readonly CultureInfo Fr = new("fr-FR");

    private static readonly Color[] Palette =
    {
        Color.FromArgb("#6D4AFF"), Color.FromArgb("#D6336C"), Color.FromArgb("#2F9E6B"),
        Color.FromArgb("#F08A1C"), Color.FromArgb("#2F7DD1")
    };

    private readonly BaseSalles _baseSalles;
    private int _nombreTotalSalles;
    private int _nombreSallesDisponibles;
    private int _nombreReservations;
    private int _reservationsAVenir;
    private int _tauxOccupation;
    private string _prochaineSalle = "Aucune réservation à venir";
    private string _prochaineDetail = "Réservez une salle en un clic";

    /// <summary>Nombre total de salles dans le système</summary>
    public int NombreTotalSalles
    {
        get => _nombreTotalSalles;
        private set => SetProperty(ref _nombreTotalSalles, value);
    }

    /// <summary>Nombre de salles actuellement disponibles pour réservation</summary>
    public int NombreSallesDisponibles
    {
        get => _nombreSallesDisponibles;
        private set => SetProperty(ref _nombreSallesDisponibles, value);
    }

    /// <summary>Nombre total de réservations effectuées</summary>
    public int NombreReservations
    {
        get => _nombreReservations;
        private set => SetProperty(ref _nombreReservations, value);
    }

    /// <summary>Réservations dont la date est aujourd'hui ou plus tard</summary>
    public int ReservationsAVenir
    {
        get => _reservationsAVenir;
        private set => SetProperty(ref _reservationsAVenir, value);
    }

    /// <summary>Pourcentage de salles non disponibles (0 à 100)</summary>
    public int TauxOccupation
    {
        get => _tauxOccupation;
        private set => SetProperty(ref _tauxOccupation, value);
    }

    /// <summary>Nom de la salle de la prochaine réservation</summary>
    public string ProchaineSalle
    {
        get => _prochaineSalle;
        private set => SetProperty(ref _prochaineSalle, value);
    }

    /// <summary>Date et plage horaire de la prochaine réservation</summary>
    public string ProchaineDetail
    {
        get => _prochaineDetail;
        private set => SetProperty(ref _prochaineDetail, value);
    }

    /// <summary>Les 4 réservations les plus récentes</summary>
    public ObservableCollection<ReservationAffichage> DernieresReservations { get; } = new();

    /// <summary>
    /// Constructeur qui injecte le service d'accès à la base
    /// </summary>
    public DashboardViewModel(BaseSalles baseSalles)
    {
        _baseSalles = baseSalles ?? throw new ArgumentNullException(nameof(baseSalles));
    }

    /// <summary>
    /// Relit la base et actualise toutes les statistiques affichées
    /// (appelé à chaque affichage de la page)
    /// </summary>
    public async Task ActualiserStatistiquesAsync()
    {
        var salles = await _baseSalles.ObtenirSallesAsync();

        NombreTotalSalles = salles.Count;
        NombreSallesDisponibles = salles.Count(s => s.EstDisponible);
        NombreReservations = await _baseSalles.CompterReservationsAsync();

        TauxOccupation = NombreTotalSalles == 0
            ? 0
            : (NombreTotalSalles - NombreSallesDisponibles) * 100 / NombreTotalSalles;

        // Réservations triées de la plus proche à la plus lointaine
        var reservations = await _baseSalles.ObtenirReservationsAsync();

        var aVenir = reservations.Where(r => r.DateReservation.Date >= DateTime.Today).ToList();
        ReservationsAVenir = aVenir.Count;

        var prochaine = aVenir.FirstOrDefault();
        ProchaineSalle = prochaine?.NomSalle ?? "Aucune réservation à venir";
        ProchaineDetail = prochaine is null
            ? "Réservez une salle en un clic"
            : $"{prochaine.DateReservation.ToString("d MMM yyyy", Fr)}, {prochaine.PlageHoraire}";

        DernieresReservations.Clear();
        foreach (var r in reservations.OrderByDescending(r => r.Id).Take(4))
        {
            var nom = r.NomSalle ?? "";
            DernieresReservations.Add(new ReservationAffichage(
                Salle: nom,
                Utilisateur: r.NomUtilisateur,
                Date: r.DateReservation.ToString("d MMM yyyy", Fr),
                Plage: r.PlageHoraire,
                Initiale: Initiale(nom),
                Couleur: Palette[nom.Sum(c => c) % Palette.Length]));
        }
    }

    // « Salle de Réunion B » -> « B »
    private static string Initiale(string nom)
    {
        var mot = nom.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
        return string.IsNullOrEmpty(mot) ? "?" : mot[..1].ToUpperInvariant();
    }
}
