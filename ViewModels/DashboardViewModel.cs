using ReservationSalles.Services;

namespace ReservationSalles.ViewModels;

/// <summary>
/// ViewModel pour le tableau de bord (Dashboard)
/// Affiche les statistiques relatives aux salles et réservations
/// </summary>
public class DashboardViewModel : ViewModelBase
{
    private readonly BaseSalles _baseSalles;
    private int _nombreTotalSalles;
    private int _nombreSallesDisponibles;
    private int _nombreReservations;

    /// <summary>
    /// Nombre total de salles dans le système
    /// </summary>
    public int NombreTotalSalles
    {
        get => _nombreTotalSalles;
        private set => SetProperty(ref _nombreTotalSalles, value);
    }

    /// <summary>
    /// Nombre de salles actuellement disponibles pour réservation
    /// </summary>
    public int NombreSallesDisponibles
    {
        get => _nombreSallesDisponibles;
        private set => SetProperty(ref _nombreSallesDisponibles, value);
    }

    /// <summary>
    /// Nombre total de réservations effectuées
    /// </summary>
    public int NombreReservations
    {
        get => _nombreReservations;
        private set => SetProperty(ref _nombreReservations, value);
    }

    /// <summary>
    /// Constructeur qui injecte le service d'accès à la base
    /// </summary>
    /// <param name="baseSalles">Service d'accès à la base SQLite</param>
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
    }
}
