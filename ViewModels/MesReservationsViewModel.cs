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
    private readonly List<Reservation> _reservationsSource = new();
    private Reservation? _reservationSelectionnee;
    private string _searchText = string.Empty;

    /// <summary>
    /// Réservations affichées (remplies depuis la base et filtrées selon la recherche)
    /// </summary>
    public ObservableCollection<Reservation> Reservations { get; } = new();

    /// <summary>
    /// Vrai si la recherche contient du texte.
    /// </summary>
    public bool ARechercheActive => !string.IsNullOrWhiteSpace(SearchText);

    /// <summary>
    /// Texte saisi pour filtrer les réservations.
    /// </summary>
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(ARechercheActive));
                AppliquerFiltre();
            }
        }
    }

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

    /// <summary>
    /// Efface le texte de recherche.
    /// </summary>
    public RelaisCommande EffacerRechercheCommand { get; }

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

        EffacerRechercheCommand = new RelaisCommande(
            execute: _ => SearchText = string.Empty,
            canExecute: _ => ARechercheActive
        );
    }

    /// <summary>
    /// Charge les réservations depuis la base dans la collection affichée
    /// </summary>
    public async Task ChargerAsync()
    {
        var reservations = await _baseSalles.ObtenirReservationsAsync();

        _reservationsSource.Clear();
        _reservationsSource.AddRange(reservations);

        ReservationSelectionnee = null;
        AppliquerFiltre();
    }

    private void AppliquerFiltre()
    {
        var termeRecherche = NormaliserTexte(SearchText);

        var reservationsAffichees = string.IsNullOrWhiteSpace(termeRecherche)
            ? _reservationsSource
            : _reservationsSource.Where(reservation =>
                ContientTexte(reservation.NomUtilisateur, termeRecherche)
                || ContientTexte(reservation.NomSalle, termeRecherche)
                || ContientTexte(reservation.TexteDate, termeRecherche)
                || ContientTexte(reservation.PlageHoraire, termeRecherche));

        Reservations.Clear();
        foreach (var reservation in reservationsAffichees)
        {
            Reservations.Add(reservation);
        }

        if (ReservationSelectionnee is not null && !Reservations.Contains(ReservationSelectionnee))
        {
            ReservationSelectionnee = null;
        }
    }

    private static string NormaliserTexte(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
            return string.Empty;

        return string.Join(' ', texte.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    private static bool ContientTexte(string? texte, string termeRecherche)
    {
        if (string.IsNullOrWhiteSpace(texte) || string.IsNullOrWhiteSpace(termeRecherche))
            return false;

        return texte.Contains(termeRecherche, StringComparison.OrdinalIgnoreCase);
    }

    private async Task ExecuterAfficherAsync()
    {
        var r = ReservationSelectionnee;
        if (r is null)
            return;

        if (Application.Current?.Windows is { Count: > 0 } windows && windows[0].Page is Page page)
        {
            await page.DisplayAlertAsync(
                "Détail de la réservation",
                $"Salle : {r.NomSalle}\nDate : {r.TexteDate}\nPlage horaire : {r.PlageHoraire}\nRéservé par : {r.NomUtilisateur}",
                "OK");
        }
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

        if (Application.Current?.Windows is not { Count: > 0 } windows || windows[0].Page is not Page page)
            return;

        bool confirme = await page.DisplayAlertAsync(
            "Supprimer la réservation",
            $"Supprimer la réservation de {reservation.NomUtilisateur} pour {reservation.NomSalle} " +
            $"le {reservation.TexteDate} ({reservation.PlageHoraire}) ?",
            "Supprimer",
            "Annuler");

        if (!confirme)
            return;

        await _baseSalles.SupprimerReservationAsync(reservation);

        _reservationsSource.Remove(reservation);
        ReservationSelectionnee = null;
        AppliquerFiltre();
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

        if (propertyName == nameof(SearchText) || propertyName == nameof(ARechercheActive))
        {
            EffacerRechercheCommand.RaiseCanExecuteChanged();
        }
    }
}
