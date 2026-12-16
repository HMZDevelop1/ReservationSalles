using SQLite;

namespace ReservationSalles.Models;

/// <summary>
/// Représente une réservation de salle.
/// Les colonnes ajoutées en phase 2 sont créées automatiquement par CreateTableAsync
/// (les réservations déjà en base sont conservées).
/// </summary>
public class Reservation
{
    /// <summary>
    /// Identifiant unique de la réservation (attribué par la base)
    /// </summary>
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    /// <summary>
    /// Identifiant de la salle réservée
    /// </summary>
    public int SalleId { get; set; }

    /// <summary>
    /// Nom de l'utilisateur qui a fait la réservation
    /// </summary>
    public string NomUtilisateur { get; set; } = string.Empty;

    /// <summary>
    /// Date de la réservation
    /// </summary>
    public DateTime DateReservation { get; set; }

    /// <summary>
    /// Plage horaire de la réservation (ex: "09:00-10:00")
    /// </summary>
    public string PlageHoraire { get; set; } = string.Empty;

    // ---------------- Phase 2 ----------------

    /// <summary>Courriel du demandeur (facultatif)</summary>
    public string? Email { get; set; }

    /// <summary>"En attente", "Approuvée" ou "Refusée" (null = En attente)</summary>
    public string? Statut { get; set; }

    /// <summary>Montant calculé (salle + matériel)</summary>
    public double Montant { get; set; }

    public bool EstPayee { get; set; }

    public int NbDocuments { get; set; }

    /// <summary>Étape de la convention (voir <see cref="Conventions"/>)</summary>
    public string? StatutConvention { get; set; }

    /// <summary>État des lieux (EDL) d'entrée réalisé ?</summary>
    public bool EdlEntreeFait { get; set; }

    /// <summary>Matériel emprunté (0 = aucun)</summary>
    public int MaterielId { get; set; }

    public int QuantiteMateriel { get; set; }

    /// <summary>Identifiant commun aux réservations d'une même série hebdomadaire</summary>
    public string? SerieId { get; set; }

    // ---------------- Affichage ----------------

    /// <summary>
    /// Nom de la salle (rempli à la lecture, non stocké dans la table Reservation)
    /// </summary>
    [Ignore]
    public string NomSalle { get; set; } = string.Empty;

    /// <summary>
    /// Date de la réservation au format jj/mm/aaaa, pour l'affichage
    /// </summary>
    [Ignore]
    public string TexteDate => DateReservation.ToString("dd/MM/yyyy");
}
