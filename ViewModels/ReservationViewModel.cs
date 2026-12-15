using ReservationSalles.Models;
using ReservationSalles.Services;
using System.Collections.ObjectModel;

namespace ReservationSalles.ViewModels;

/// <summary>
/// ViewModel pour le formulaire de réservation
/// Reçoit les infos de la salle et gère la création d'une réservation
/// </summary>
[QueryProperty(nameof(SalleId), "SalleId")]
[QueryProperty(nameof(NomSalle), "NomSalle")]
[QueryProperty(nameof(ReservationId), "ReservationId")]
public class ReservationViewModel : ViewModelBase
{
    private readonly BaseSalles _baseSalles;
    private Reservation? _reservationEnCours;
    private int _reservationId;
    private string _titrePage = "Réserver une salle";
    private string _texteBouton = "Confirmer la réservation";
    private int _salleId;
    private string _nomSalle = string.Empty;
    private string _nomUtilisateur = string.Empty;
    private DateTime _dateReservation = DateTime.Now.AddDays(1);
    private string _plageHoraire = string.Empty;
    private string _messageErreur = string.Empty;

    /// <summary>
    /// Identifiant de la réservation à modifier (0 = nouvelle réservation)
    /// </summary>
    public int ReservationId
    {
        get => _reservationId;
        set
        {
            if (SetProperty(ref _reservationId, value) && value > 0)
            {
                _ = ChargerReservationAsync(value);
            }
        }
    }

    public string TitrePage
    {
        get => _titrePage;
        private set => SetProperty(ref _titrePage, value);
    }

    public string TexteBouton
    {
        get => _texteBouton;
        private set => SetProperty(ref _texteBouton, value);
    }

    public int SalleId
    {
        get => _salleId;
        set
        {
            if (SetProperty(ref _salleId, value))
            {
                _ = ActualiserPlagesAsync();
            }
        }
    }

    public string NomSalle
    {
        get => _nomSalle;
        set => SetProperty(ref _nomSalle, value ?? string.Empty);
    }

    public string NomUtilisateur
    {
        get => _nomUtilisateur;
        set => SetProperty(ref _nomUtilisateur, value ?? string.Empty);
    }

    public DateTime DateReservation
    {
        get => _dateReservation;
        set
        {
            if (SetProperty(ref _dateReservation, value))
            {
                _ = ActualiserPlagesAsync();
            }
        }
    }

    public string PlageHoraire
    {
        get => _plageHoraire;
        set => SetProperty(ref _plageHoraire, value ?? string.Empty);
    }

    public string MessageErreur
    {
        get => _messageErreur;
        set
        {
            if (SetProperty(ref _messageErreur, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(AfficherErreur));
            }
        }
    }

    /// <summary>
    /// Vrai quand il y a un message d'erreur à afficher
    /// </summary>
    public bool AfficherErreur => !string.IsNullOrEmpty(MessageErreur);

    private static readonly string[] ToutesLesPlages =
    {
        "08:00-09:00",
        "09:00-10:00",
        "10:00-11:00",
        "11:00-12:00",
        "12:00-13:00",
        "13:00-14:00",
        "14:00-15:00",
        "15:00-16:00",
        "16:00-17:00",
        "17:00-18:00"
    };

    private int _versionActualisation;
    private bool _aucunePlageDisponible;

    /// <summary>
    /// Plages horaires encore libres pour la salle et la date choisies
    /// </summary>
    public ObservableCollection<string> PlagesDisponibles { get; } = new();

    /// <summary>
    /// Vrai quand toutes les plages de la journée sont déjà réservées
    /// </summary>
    public bool AucunePlageDisponible
    {
        get => _aucunePlageDisponible;
        private set => SetProperty(ref _aucunePlageDisponible, value);
    }

    /// <summary>
    /// Recalcule la liste des plages libres (salle + date) en retirant celles déjà réservées
    /// </summary>
    private async Task ActualiserPlagesAsync()
    {
        if (SalleId <= 0)
            return;

        int version = ++_versionActualisation;

        try
        {
            var reservees = await _baseSalles.ObtenirPlagesReserveesAsync(
                SalleId, DateReservation, _reservationEnCours?.Id);

            // Une actualisation plus récente a démarré : on ignore ce résultat
            if (version != _versionActualisation)
                return;

            var libres = ToutesLesPlages.Where(p => !reservees.Contains(p)).ToList();

            PlagesDisponibles.Clear();
            foreach (var plage in libres)
            {
                PlagesDisponibles.Add(plage);
            }

            AucunePlageDisponible = libres.Count == 0;

            // Si la plage choisie vient d'être prise, on la désélectionne
            if (!string.IsNullOrEmpty(PlageHoraire) && !libres.Contains(PlageHoraire))
            {
                PlageHoraire = string.Empty;
            }
        }
        catch (Exception ex)
        {
            MessageErreur = $"Erreur lors du chargement des plages horaires: {ex.Message}";
        }
    }

    public RelaisCommandeAsync ConfirmerCommand { get; }

    public ReservationViewModel(BaseSalles baseSalles)
    {
        _baseSalles = baseSalles ?? throw new ArgumentNullException(nameof(baseSalles));

        ConfirmerCommand = new RelaisCommandeAsync(
            executeAsync: _ => ExecuterConfirmerAsync(),
            canExecute: _ => !string.IsNullOrWhiteSpace(NomUtilisateur)
        );
    }

    /// <summary>
    /// Charge une réservation existante dans le formulaire (mode modification)
    /// </summary>
    private async Task ChargerReservationAsync(int id)
    {
        try
        {
            var reservation = await _baseSalles.ObtenirReservationAsync(id);
            if (reservation is null)
            {
                MessageErreur = "Cette réservation n'existe plus.";
                return;
            }

            var salle = await _baseSalles.ObtenirSalleAsync(reservation.SalleId);

            _reservationEnCours = reservation;
            SalleId = reservation.SalleId;
            NomSalle = salle?.Nom ?? string.Empty;
            NomUtilisateur = reservation.NomUtilisateur;
            DateReservation = reservation.DateReservation;
            PlageHoraire = reservation.PlageHoraire;

            TitrePage = "Modifier la réservation";
            TexteBouton = "Enregistrer les modifications";

            // La plage de cette réservation reste choisissable (elle est ignorée dans le calcul)
            await ActualiserPlagesAsync();
        }
        catch (Exception ex)
        {
            MessageErreur = $"Erreur lors du chargement de la réservation: {ex.Message}";
        }
    }

    private async Task ExecuterConfirmerAsync()
    {
        MessageErreur = string.Empty;

        if (string.IsNullOrWhiteSpace(NomUtilisateur))
        {
            MessageErreur = "Veuillez entrer votre nom.";
            return;
        }

        if (string.IsNullOrWhiteSpace(PlageHoraire))
        {
            MessageErreur = "Veuillez sélectionner une plage horaire.";
            return;
        }

        if (DateReservation < DateTime.Now.Date)
        {
            MessageErreur = "La date de réservation ne peut pas être dans le passé.";
            return;
        }

        try
        {
            var enModification = _reservationEnCours is not null;

            // Une nouvelle réservation exige une salle existante et disponible
            if (!enModification)
            {
                var salle = await _baseSalles.ObtenirSalleAsync(SalleId);

                if (salle is null)
                {
                    MessageErreur = "Cette salle n'existe pas.";
                    return;
                }

                if (!salle.EstDisponible)
                {
                    MessageErreur = "Cette salle est occupée et ne peut pas être réservée.";
                    return;
                }
            }

            // En modification, on ignore la réservation elle-même dans la vérification
            if (await _baseSalles.PlageDejaReserveeAsync(
                    SalleId, DateReservation, PlageHoraire, _reservationEnCours?.Id))
            {
                MessageErreur = "Cette plage horaire est déjà réservée pour cette salle.";
                return;
            }

            if (_reservationEnCours is not null)
            {
                _reservationEnCours.NomUtilisateur = NomUtilisateur;
                _reservationEnCours.DateReservation = DateReservation;
                _reservationEnCours.PlageHoraire = PlageHoraire;

                await _baseSalles.ModifierReservationAsync(_reservationEnCours);

                if (Application.Current?.Windows is { Count: > 0 } windows && windows[0].Page is Page page)
                {
                    await page.DisplayAlertAsync(
                        "Succès",
                        $"Réservation modifiée pour {NomSalle} le {DateReservation:dd/MM/yyyy} de {PlageHoraire}.",
                        "OK");
                }
            }
            else
            {
                var reservation = new Reservation
                {
                    SalleId = SalleId,
                    NomUtilisateur = NomUtilisateur,
                    DateReservation = DateReservation,
                    PlageHoraire = PlageHoraire
                };

                await _baseSalles.AjouterReservationAsync(reservation);

                if (Application.Current?.Windows is { Count: > 0 } windows && windows[0].Page is Page page)
                {
                    await page.DisplayAlertAsync(
                        "Succès",
                        $"Réservation confirmée pour {NomSalle} le {DateReservation:dd/MM/yyyy} de {PlageHoraire}.",
                        "OK");
                }
            }

            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            MessageErreur = $"Erreur lors de l'enregistrement de la réservation: {ex.Message}";
        }
    }

    protected override void OnPropertyChanged(string propertyName = "")
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName == nameof(NomUtilisateur))
        {
            ConfirmerCommand.RaiseCanExecuteChanged();
        }
    }
}
