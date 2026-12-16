using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using System.Windows.Input;
using ReservationSalles.Models;
using ReservationSalles.Services;

namespace ReservationSalles.ViewModels;

/// <summary>
/// Formulaire de réservation, en création ou en modification.
/// Paramètres de navigation : "SalleId" (création) ou "ReservationId" (modification).
/// Le Picker des plages n'affiche que les plages encore libres (PlagesDisponibles).
/// </summary>
public class ReservationViewModel : BaseViewModel, IQueryAttributable
{
    private static readonly Regex ModeleCourriel = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    private readonly BaseSalles _base;
    private int _salleIdDemandee;
    private int _reservationId;
    private Reservation? _reservationOriginale;
    private int _versionCalcul;

    private string _nomUtilisateur = string.Empty;
    private string _email = string.Empty;
    private List<Salle> _salles = new();
    private Salle? _salleSelectionnee;
    private DateTime? _dateReservation = DateTime.Today;
    private string _plageHoraire = string.Empty;
    private bool _aucunePlageDisponible;
    private List<Materiel> _materiels = new();
    private Materiel? _materielSelectionne;
    private double _quantite = 1;
    private bool _estRecurrente;
    private double _nbSemaines = 2;
    private string _messageErreur = string.Empty;

    public ReservationViewModel(BaseSalles baseSalles)
    {
        _base = baseSalles;
        ConfirmerCommand = new Command(async () => await ConfirmerAsync());
    }

    public ICommand ConfirmerCommand { get; }

    // ---------- Mode création / modification ----------

    public bool EstModeCreation => _reservationId == 0;

    public string TitrePage => EstModeCreation ? "Nouvelle réservation" : "Modifier la réservation";

    public string TexteBouton => EstModeCreation ? "Confirmer la réservation" : "Enregistrer les modifications";

    // ---------- Demandeur ----------

    public string NomUtilisateur { get => _nomUtilisateur; set => SetProperty(ref _nomUtilisateur, value ?? string.Empty); }

    public string Email { get => _email; set => SetProperty(ref _email, value ?? string.Empty); }

    // ---------- Salle ----------

    public List<Salle> Salles { get => _salles; set => SetProperty(ref _salles, value); }

    public Salle? SalleSelectionnee
    {
        get => _salleSelectionnee;
        set
        {
            if (SetProperty(ref _salleSelectionnee, value))
            {
                OnPropertyChanged(nameof(NomSalle));
                OnPropertyChanged(nameof(InfoSalle));
                OnPropertyChanged(nameof(MontantEstime));
                _ = RecalculerPlagesAsync();
            }
        }
    }

    public string NomSalle => SalleSelectionnee?.Nom ?? "Choisissez une salle";

    public string InfoSalle => SalleSelectionnee is null
        ? string.Empty
        : $"{SalleSelectionnee.TexteCapacite} · {SalleSelectionnee.Localisation} · {SalleSelectionnee.TexteTarif}";

    // ---------- Date et plage ----------

    public DateTime? DateReservation
    {
        get => _dateReservation;
        set
        {
            if (SetProperty(ref _dateReservation, value))
            {
                _ = RecalculerPlagesAsync();
            }
        }
    }

    /// <summary>Plages encore libres pour la salle et la date choisies</summary>
    public ObservableCollection<string> PlagesDisponibles { get; } = new();

    public string PlageHoraire
    {
        get => _plageHoraire;
        set
        {
            if (SetProperty(ref _plageHoraire, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(MontantEstime));
            }
        }
    }

    public bool AucunePlageDisponible { get => _aucunePlageDisponible; set => SetProperty(ref _aucunePlageDisponible, value); }

    // ---------- Matériel ----------

    public List<Materiel> Materiels { get => _materiels; set => SetProperty(ref _materiels, value); }

    public Materiel? MaterielSelectionne
    {
        get => _materielSelectionne;
        set
        {
            if (SetProperty(ref _materielSelectionne, value))
            {
                OnPropertyChanged(nameof(MaterielChoisi));
                OnPropertyChanged(nameof(MontantEstime));
            }
        }
    }

    public bool MaterielChoisi => MaterielSelectionne is { Id: > 0 };

    public double Quantite
    {
        get => _quantite;
        set
        {
            if (SetProperty(ref _quantite, value))
            {
                OnPropertyChanged(nameof(QuantiteTexte));
                OnPropertyChanged(nameof(MontantEstime));
            }
        }
    }

    public string QuantiteTexte => $"Quantité : {(int)Quantite}";

    // ---------- Série hebdomadaire ----------

    public bool EstRecurrente
    {
        get => _estRecurrente;
        set
        {
            if (SetProperty(ref _estRecurrente, value))
            {
                OnPropertyChanged(nameof(MontantEstime));
            }
        }
    }

    public double NbSemaines
    {
        get => _nbSemaines;
        set
        {
            if (SetProperty(ref _nbSemaines, value))
            {
                OnPropertyChanged(nameof(NbSemainesTexte));
                OnPropertyChanged(nameof(MontantEstime));
            }
        }
    }

    public string NbSemainesTexte => $"{(int)NbSemaines} semaines (même jour, même plage)";

    private int NbOccurrences => EstModeCreation && EstRecurrente ? Math.Max(2, (int)NbSemaines) : 1;

    // ---------- Montant et erreurs ----------

    public string MontantEstime
    {
        get
        {
            if (SalleSelectionnee is null || string.IsNullOrEmpty(PlageHoraire))
            {
                return "—";
            }

            double unitaire = BaseSalles.CalculerMontant(SalleSelectionnee, PlageHoraire, MaterielSelectionne, (int)Quantite);
            return NbOccurrences > 1
                ? $"{Formats.Argent(unitaire * NbOccurrences)} ({NbOccurrences} × {Formats.Argent(unitaire)})"
                : Formats.Argent(unitaire);
        }
    }

    public string MessageErreur
    {
        get => _messageErreur;
        set
        {
            if (SetProperty(ref _messageErreur, value))
            {
                OnPropertyChanged(nameof(AfficherErreur));
            }
        }
    }

    public bool AfficherErreur => !string.IsNullOrEmpty(MessageErreur);

    // ---------- Chargement ----------

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("SalleId", out var salle) && int.TryParse(salle?.ToString(), out int salleId))
        {
            _salleIdDemandee = salleId;
        }

        if (query.TryGetValue("ReservationId", out var reservation) && int.TryParse(reservation?.ToString(), out int reservationId))
        {
            _reservationId = reservationId;
            OnPropertyChanged(nameof(EstModeCreation));
            OnPropertyChanged(nameof(TitrePage));
            OnPropertyChanged(nameof(TexteBouton));
        }
    }

    /// <summary>
    /// Charge les listes (salles, matériel) et, en modification, la réservation à modifier
    /// </summary>
    public async Task ChargerAsync()
    {
        try
        {
            int salleId = SalleSelectionnee?.Id ?? _salleIdDemandee;
            int materielId = MaterielSelectionne?.Id ?? 0;

            if (_reservationId > 0 && _reservationOriginale is null)
            {
                _reservationOriginale = await _base.ObtenirReservationAsync(_reservationId);
                if (_reservationOriginale is not null)
                {
                    var r = _reservationOriginale;
                    NomUtilisateur = r.NomUtilisateur;
                    Email = r.Email ?? string.Empty;
                    DateReservation = r.DateReservation.Date;
                    PlageHoraire = r.PlageHoraire;
                    Quantite = Math.Max(1, r.QuantiteMateriel);
                    salleId = r.SalleId;
                    materielId = r.MaterielId;
                }
            }

            Salles = await _base.ObtenirSallesAsync();
            var materiels = await _base.ObtenirMaterielsAsync();
            materiels.Insert(0, new Materiel { Id = 0, Nom = "Aucun matériel" });
            Materiels = materiels;

            SalleSelectionnee = Salles.FirstOrDefault(s => s.Id == salleId);
            MaterielSelectionne = Materiels.FirstOrDefault(m => m.Id == materielId) ?? Materiels[0];
            await RecalculerPlagesAsync();
        }
        catch (Exception ex)
        {
            await AlerteAsync("Erreur", ex.Message);
        }
    }

    /// <summary>
    /// Recalcule les plages libres : on retire celles qui chevauchent une réservation existante
    /// et, pour aujourd'hui, celles qui sont déjà commencées.
    /// </summary>
    private async Task RecalculerPlagesAsync()
    {
        int version = ++_versionCalcul;
        var salle = SalleSelectionnee;
        DateTime jour = (DateReservation ?? DateTime.Today).Date;
        int? ignorer = _reservationId > 0 ? _reservationId : null;

        var plagesPrises = salle is null
            ? new List<string>()
            : await _base.ObtenirPlagesReserveesAsync(salle.Id, jour, ignorer);

        if (version != _versionCalcul)
        {
            return; // un calcul plus récent a été lancé entre-temps
        }

        var libres = PlagesHoraires.Toutes
            .Where(p => !plagesPrises.Any(prise => PlagesHoraires.SeChevauchent(prise, p)))
            .Where(p => jour > DateTime.Today
                        || !PlagesHoraires.TryLire(p, out var debut, out _)
                        || debut > DateTime.Now.TimeOfDay)
            .ToList();

        // En modification, on garde la plage d'origine même si elle n'est pas dans la liste standard
        var origine = _reservationOriginale;
        if (origine is not null && salle?.Id == origine.SalleId && jour == origine.DateReservation.Date
            && !libres.Contains(origine.PlageHoraire))
        {
            libres.Insert(0, origine.PlageHoraire);
        }

        string plageActuelle = PlageHoraire;
        PlagesDisponibles.Clear();
        foreach (var plage in libres)
        {
            PlagesDisponibles.Add(plage);
        }

        if (!string.IsNullOrEmpty(plageActuelle) && !PlagesDisponibles.Contains(plageActuelle))
        {
            PlageHoraire = string.Empty;
        }

        AucunePlageDisponible = salle is not null && PlagesDisponibles.Count == 0;
    }

    // ---------- Validation et enregistrement ----------

    private async Task ConfirmerAsync()
    {
        if (EstOccupe)
        {
            return;
        }

        EstOccupe = true;
        MessageErreur = string.Empty;
        try
        {
            var erreurs = new List<string>();
            if (string.IsNullOrWhiteSpace(NomUtilisateur))
            {
                erreurs.Add("• Le nom est obligatoire.");
            }

            if (!string.IsNullOrWhiteSpace(Email) && !ModeleCourriel.IsMatch(Email.Trim()))
            {
                erreurs.Add("• Le courriel n'est pas valide.");
            }

            if (SalleSelectionnee is null)
            {
                erreurs.Add("• Choisissez une salle.");
            }
            else if (!SalleSelectionnee.EstDisponible)
            {
                erreurs.Add("• Cette salle est occupée et ne peut pas être réservée.");
            }

            if (DateReservation is null || DateReservation.Value.Date < DateTime.Today)
            {
                erreurs.Add("• La date ne peut pas être dans le passé.");
            }

            if (string.IsNullOrEmpty(PlageHoraire))
            {
                erreurs.Add("• Choisissez une plage horaire.");
            }

            if (erreurs.Count > 0)
            {
                MessageErreur = string.Join(Environment.NewLine, erreurs);
                return;
            }

            var salle = SalleSelectionnee!;
            string plage = PlageHoraire;
            DateTime premierJour = DateReservation!.Value.Date;
            var materiel = MaterielChoisi ? MaterielSelectionne : null;
            int quantite = materiel is null ? 0 : (int)Quantite;
            int? ignorer = _reservationId > 0 ? _reservationId : null;
            var jours = Enumerable.Range(0, NbOccurrences).Select(i => premierJour.AddDays(7 * i)).ToList();

            // Conflits : salle déjà prise ou matériel insuffisant
            foreach (var jour in jours)
            {
                if (await _base.PlageDejaReserveeAsync(salle.Id, jour, plage, ignorer))
                {
                    erreurs.Add($"• {salle.Nom} est déjà réservée le {Formats.Date(jour)} sur cette plage.");
                }

                if (materiel is not null)
                {
                    int disponible = await _base.QuantiteMaterielDisponibleAsync(materiel, jour, plage, ignorer);
                    if (disponible < quantite)
                    {
                        erreurs.Add($"• {materiel.Nom} : seulement {disponible} disponible(s) le {Formats.Date(jour)}.");
                    }
                }
            }

            if (erreurs.Count > 0)
            {
                MessageErreur = string.Join(Environment.NewLine, erreurs);
                return;
            }

            double montant = BaseSalles.CalculerMontant(salle, plage, materiel, quantite);

            if (!EstModeCreation && _reservationOriginale is not null)
            {
                // ----- Modification -----
                var r = _reservationOriginale;
                r.NomUtilisateur = NomUtilisateur.Trim();
                r.Email = string.IsNullOrWhiteSpace(Email) ? null : Email.Trim();
                r.SalleId = salle.Id;
                r.DateReservation = premierJour;
                r.PlageHoraire = plage;
                r.MaterielId = materiel?.Id ?? 0;
                r.QuantiteMateriel = quantite;
                r.Montant = montant;
                await _base.ModifierReservationAsync(r);

                await AlerteAsync("Réservation modifiée", "Les modifications ont été enregistrées.");
                await Shell.Current.GoToAsync("..");
                return;
            }

            // ----- Création (une ou plusieurs occurrences) -----
            string? serieId = jours.Count > 1 ? Guid.NewGuid().ToString("N") : null;
            var reservations = jours.Select(jour => new Reservation
            {
                SalleId = salle.Id,
                NomUtilisateur = NomUtilisateur.Trim(),
                Email = string.IsNullOrWhiteSpace(Email) ? null : Email.Trim(),
                DateReservation = jour,
                PlageHoraire = plage,
                Statut = Statuts.EnAttente,
                StatutConvention = Conventions.AGenerer,
                Montant = montant,
                MaterielId = materiel?.Id ?? 0,
                QuantiteMateriel = quantite,
                SerieId = serieId,
            }).ToList();

            await _base.AjouterReservationsAsync(reservations);

            string resume = reservations.Count > 1
                ? $"{reservations.Count} réservations (série hebdomadaire) ont été créées."
                : "La réservation a été créée.";
            await AlerteAsync("Demande envoyée", $"{resume}\nStatut : en attente d'approbation.");
            await Shell.Current.GoToAsync("//GestionReservationsPage");
        }
        catch (Exception ex)
        {
            MessageErreur = "Erreur lors de l'enregistrement : " + ex.Message;
        }
        finally
        {
            EstOccupe = false;
        }
    }
}
