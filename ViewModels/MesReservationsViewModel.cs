using ReservationSalles.Models;
using ReservationSalles.Services;
using System.Collections.ObjectModel;

namespace ReservationSalles.ViewModels;

/// <summary>
/// ViewModel de la page « Mes réservations »
/// Affiche les réservations de la base et permet d'en afficher le détail, d'en modifier et d'en supprimer
/// </summary>
public class MesReservationsViewModel : ViewModelBase
{
    private readonly BaseSalles _baseSalles;
    private Reservation? _reservationSelectionnee;

    /// <summary>
    /// Réservations affichées (remplies depuis la base)
    /// </summary>
    public ObservableCollection<Reservation> Reservations { get; } = new();

    /// <summary>
    /// Réservation actuellement sélectionnée par l'utilisateur
    /// </summary>
    public Reservation? ReservationSelectionnee
    {
        get => _reservationSelectionnee;
        set => SetProperty(ref _reservationSelectionnee, value);
    }

    /// <summary>
    /// Afficher : montre le détail de la réservation sélectionnée
    /// </summary>
    public RelaisCommandeAsync AfficherCommand { get; }

    /// <summary>
    /// Modifier : ouvre le formulaire avec la réservation sélectionnée
    /// </summary>
    public RelaisCommandeAsync ModifierCommand { get; }

    /// <summary>
    /// Supprimer : supprime la réservation sélectionnée après confirmation
    /// </summary>
    public RelaisCommandeAsync SupprimerCommand { get; }

    public MesReservationsViewModel(BaseSalles baseSalles)
    {
        _baseSalles = baseSalles ?? throw new ArgumentNullException(nameof(baseSalles));

        AfficherCommand = new RelaisCommandeAsync(
            executeAsync: _ => ExecuterAfficherAsync(),
            canExecute: _ => ReservationSelectionnee is not null
        );

        ModifierCommand = new RelaisCommandeAsync(
            executeAsync: _ => ExecuterModifierAsync(),
            canExecute: _ => ReservationSelectionnee is not null
        );

        SupprimerCommand = new RelaisCommandeAsync(
            executeAsync: _ => ExecuterSupprimerAsync(),
            canExecute: _ => ReservationSelectionnee is not null
        );
    }

    /// <summary>
    /// Charge les réservations depuis la base dans la collection affichée
    /// </summary>
    public async Task ChargerAsync()
    {
        var reservations = await _baseSalles.ObtenirReservationsAsync();

        Reservations.Clear();
        foreach (var reservation in reservations)
        {
            Reservations.Add(reservation);
        }
    }

    private async Task ExecuterAfficherAsync()
    {
        var r = ReservationSelectionnee;
        if (r is null)
            return;

        await Application.Current!.MainPage!.DisplayAlert(
            "Détail de la réservation",
            $"Salle : {r.NomSalle}\nDate : {r.TexteDate}\nPlage horaire : {r.PlageHoraire}\nRéservé par : {r.NomUtilisateur}",
            "OK");
    }

    private async Task ExecuterModifierAsync()
    {
        if (ReservationSelectionnee is null)
            return;

        await Shell.Current.GoToAsync(
            "ReservationPage",
            new Dictionary<string, object>
            {
                ["ReservationId"] = ReservationSelectionnee.Id
            });
    }

    private async Task ExecuterSupprimerAsync()
    {
        var reservation = ReservationSelectionnee;
        if (reservation is null)
            return;

        bool confirme = await Application.Current!.MainPage!.DisplayAlert(
            "Supprimer la réservation",
            $"Supprimer la réservation de {reservation.NomUtilisateur} pour {reservation.NomSalle} " +
            $"le {reservation.TexteDate} ({reservation.PlageHoraire}) ?",
            "Supprimer",
            "Annuler");

        if (!confirme)
            return;

        await _baseSalles.SupprimerReservationAsync(reservation);

        ReservationSelectionnee = null;
        Reservations.Remove(reservation);
    }

    /// <summary>
    /// Met à jour l'état des boutons Modifier et Supprimer quand la sélection change
    /// </summary>
    protected override void OnPropertyChanged(string propertyName = "")
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName == nameof(ReservationSelectionnee))
        {
            AfficherCommand.RaiseCanExecuteChanged();
            ModifierCommand.RaiseCanExecuteChanged();
            SupprimerCommand.RaiseCanExecuteChanged();
        }
    }
}
