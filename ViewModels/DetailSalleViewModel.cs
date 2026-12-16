using System.Windows.Input;
using ReservationSalles.Models;
using ReservationSalles.Services;

namespace ReservationSalles.ViewModels;

/// <summary>
/// Détail d'une salle. Reçoit "SalleId" depuis la liste (paramètre de navigation).
/// </summary>
public class DetailSalleViewModel : BaseViewModel, IQueryAttributable
{
    private readonly BaseSalles _base;
    private int _salleId;
    private Salle? _salle;
    private List<ResumeReservation> _prochainesReservations = new();

    public DetailSalleViewModel(BaseSalles baseSalles)
    {
        _base = baseSalles;
        ReserverCommand = new Command(async () => await ReserverAsync());
    }

    public ICommand ReserverCommand { get; }

    public Salle? Salle
    {
        get => _salle;
        set
        {
            if (SetProperty(ref _salle, value))
            {
                OnPropertyChanged(nameof(EquipementsText));
            }
        }
    }

    /// <summary>Équipements sous forme de liste à puces</summary>
    public string EquipementsText => Salle is null || Salle.Equipements.Count == 0
        ? "Aucun équipement"
        : string.Join(Environment.NewLine, Salle.Equipements.Select(e => "• " + e));

    public List<ResumeReservation> ProchainesReservations
    {
        get => _prochainesReservations;
        set
        {
            if (SetProperty(ref _prochainesReservations, value))
            {
                OnPropertyChanged(nameof(AucuneReservation));
            }
        }
    }

    public bool AucuneReservation => ProchainesReservations.Count == 0;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("SalleId", out var valeur) && int.TryParse(valeur?.ToString(), out int id))
        {
            _salleId = id;
            _ = ChargerAsync();
        }
    }

    public async Task ChargerAsync()
    {
        if (_salleId == 0)
        {
            return;
        }

        try
        {
            Salle = await _base.ObtenirSalleAsync(_salleId);
            var reservations = await _base.ObtenirReservationsSalleAsync(_salleId);
            ProchainesReservations = reservations
                .Where(r => r.DateReservation.Date >= DateTime.Today && Statuts.Normaliser(r.Statut) != Statuts.Refusee)
                .OrderBy(r => r.DateReservation.Date)
                .ThenBy(r => r.PlageHoraire)
                .Take(5)
                .Select(r => ResumeReservation.Creer(r, r.NomUtilisateur))
                .ToList();
        }
        catch (Exception ex)
        {
            await AlerteAsync("Erreur", ex.Message);
        }
    }

    private async Task ReserverAsync()
    {
        if (Salle is null)
        {
            return;
        }

        if (!Salle.EstDisponible)
        {
            await AlerteAsync("Salle occupée", "Cette salle n'est pas disponible à la réservation.");
            return;
        }

        await Shell.Current.GoToAsync($"ReservationPage?SalleId={Salle.Id}");
    }
}
