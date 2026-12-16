using System.Windows.Input;
using ReservationSalles.Models;
using ReservationSalles.Services;

namespace ReservationSalles.ViewModels;

/// <summary>Une carte « réservation » dans l'écran de gestion.</summary>
public class LigneReservationViewModel : ElementListe
{
    private static readonly string[] ProprietesAffichees =
    {
        nameof(StatutTexte), nameof(StatutFond), nameof(StatutCouleur),
        nameof(PaiementTexte), nameof(PaiementFond), nameof(PaiementCouleur),
        nameof(DocumentsTexte), nameof(DocumentsFond), nameof(DocumentsCouleur),
        nameof(ConventionTexte), nameof(ConventionFond), nameof(ConventionCouleur),
        nameof(EdlTexte), nameof(EdlFond), nameof(EdlCouleur),
    };

    private readonly string _nomSalle;
    private readonly Materiel? _materiel;
    private readonly bool _modeMateriel;
    private readonly bool _enfantSerie;

    public LigneReservationViewModel(
        Reservation reservation,
        string nomSalle,
        Materiel? materiel,
        bool modeMateriel,
        bool enfantSerie,
        GestionReservationsViewModel parent)
    {
        Reservation = reservation;
        _nomSalle = nomSalle;
        _materiel = materiel;
        _modeMateriel = modeMateriel;
        _enfantSerie = enfantSerie;

        StatutCommand = new Command(async () => await parent.ChangerStatutAsync(this));
        PaiementCommand = new Command(async () => await parent.BasculerPaiementAsync(this));
        DocumentsCommand = new Command(async () => await parent.GererDocumentsAsync(this));
        ConventionCommand = new Command(async () => await parent.ChangerConventionAsync(this));
        EdlCommand = new Command(async () => await parent.BasculerEdlAsync(this));
    }

    public Reservation Reservation { get; }

    public ICommand StatutCommand { get; }

    public ICommand PaiementCommand { get; }

    public ICommand DocumentsCommand { get; }

    public ICommand ConventionCommand { get; }

    public ICommand EdlCommand { get; }

    // ----- En-tête -----

    public string Titre => _modeMateriel && _materiel is not null
        ? $"📦 {_materiel.Nom} × {Reservation.QuantiteMateriel}"
        : _nomSalle;

    public string SousTitre => string.IsNullOrWhiteSpace(Reservation.Email)
        ? Reservation.NomUtilisateur
        : $"{Reservation.NomUtilisateur} · {Reservation.Email}";

    public string DateTexte
    {
        get
        {
            string texte = $"📅 {Formats.Date(Reservation.DateReservation)} · {Reservation.PlageHoraire}";
            return _modeMateriel ? $"{texte} · {_nomSalle}" : texte;
        }
    }

    public bool AMateriel => !_modeMateriel && _materiel is not null && Reservation.QuantiteMateriel > 0;

    public string MaterielBadge => $"📦 {Reservation.QuantiteMateriel} matériel";

    public bool EstDansSerie => !_enfantSerie && !string.IsNullOrEmpty(Reservation.SerieId);

    public Thickness Marge => _enfantSerie ? new Thickness(18, 0, 0, 0) : new Thickness(0);

    // ----- Statut -----

    public string StatutTexte => "● " + Statuts.Normaliser(Reservation.Statut) + " ▾";

    public Color StatutFond => Couleurs.FondStatut(Reservation.Statut);

    public Color StatutCouleur => Couleurs.TexteStatut(Reservation.Statut);

    // ----- Paiement -----

    public string PaiementTexte => (Reservation.EstPayee ? "✓ Payée · " : "$ À payer · ") + Formats.Argent(Reservation.Montant);

    public Color PaiementFond => Reservation.EstPayee ? Couleurs.VertFond : Couleurs.NeutreFond;

    public Color PaiementCouleur => Reservation.EstPayee ? Couleurs.VertTexte : Couleurs.NeutreTexte;

    // ----- Documents -----

    public string DocumentsTexte => Reservation.NbDocuments > 0 ? $"📄 Documents ({Reservation.NbDocuments})" : "📄 Aucun document";

    public Color DocumentsFond => Reservation.NbDocuments > 0 ? Couleurs.BleuFond : Couleurs.NeutreFond;

    public Color DocumentsCouleur => Reservation.NbDocuments > 0 ? Couleurs.BleuTexte : Couleurs.NeutreTexte;

    // ----- Convention -----

    public string ConventionTexte => "📝 " + Conventions.Normaliser(Reservation.StatutConvention);

    public Color ConventionFond => Couleurs.FondConvention(Reservation.StatutConvention);

    public Color ConventionCouleur => Couleurs.TexteConvention(Reservation.StatutConvention);

    // ----- État des lieux d'entrée -----

    public string EdlTexte => Reservation.EdlEntreeFait ? "✓ EDL d'entrée fait" : "📋 EDL d'entrée";

    public Color EdlFond => Reservation.EdlEntreeFait ? Couleurs.VertFond : Couleurs.NeutreFond;

    public Color EdlCouleur => Reservation.EdlEntreeFait ? Couleurs.VertTexte : Couleurs.NeutreTexte;

    /// <summary>Met à jour l'affichage après une modification.</summary>
    public void Notifier()
    {
        foreach (string nom in ProprietesAffichees)
        {
            OnPropertyChanged(nom);
        }
    }
}

/// <summary>Une carte « série » (réservations hebdomadaires regroupées).</summary>
public class LigneSerieViewModel : ElementListe
{
    private readonly string _nomSalle;
    private readonly bool _ouverte;

    public LigneSerieViewModel(
        string serieId,
        List<Reservation> reservations,
        string nomSalle,
        bool ouverte,
        GestionReservationsViewModel parent)
    {
        SerieId = serieId;
        Reservations = reservations;
        _nomSalle = nomSalle;
        _ouverte = ouverte;

        ToutApprouverCommand = new Command(async () => await parent.ChangerStatutSerieAsync(this, Statuts.Approuvee));
        ToutRefuserCommand = new Command(async () => await parent.ChangerStatutSerieAsync(this, Statuts.Refusee));
        DetailsCommand = new Command(() => parent.BasculerSerie(this));
    }

    public string SerieId { get; }

    public List<Reservation> Reservations { get; }

    public ICommand ToutApprouverCommand { get; }

    public ICommand ToutRefuserCommand { get; }

    public ICommand DetailsCommand { get; }

    private Reservation Premiere => Reservations[0];

    public string Titre => $"🔁 {_nomSalle}";

    public string NbOccurrencesTexte => $"Série · {Reservations.Count} occ.";

    public string SousTitre => string.IsNullOrWhiteSpace(Premiere.Email)
        ? Premiere.NomUtilisateur
        : $"{Premiere.NomUtilisateur} · {Premiere.Email}";

    public string PeriodeTexte
    {
        get
        {
            var derniere = Reservations[^1];
            return $"📅 {Formats.DateCourte(Premiere.DateReservation)} → {Formats.Date(derniere.DateReservation)} · {Premiere.PlageHoraire}";
        }
    }

    public string TotalTexte
    {
        get
        {
            int approuvees = Reservations.Count(r => r.Statut == Statuts.Approuvee);
            return $"{Formats.Argent(Reservations.Sum(r => r.Montant))} au total · ✓ {approuvees}/{Reservations.Count} approuvée(s)";
        }
    }

    public string ToutApprouverTexte =>
        $"✓ Tout approuver ({Reservations.Count(r => Statuts.Normaliser(r.Statut) != Statuts.Approuvee)})";

    public string DetailsTexte => _ouverte ? "Masquer ▴" : "Détails ▾";

    public void Notifier()
    {
        OnPropertyChanged(nameof(TotalTexte));
        OnPropertyChanged(nameof(ToutApprouverTexte));
    }
}
