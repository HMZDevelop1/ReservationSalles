using SQLite;

namespace ReservationSalles.Models;

/// <summary>
/// Matériel prêté avec une salle (projecteur, chaises, micro…).
/// </summary>
public class Materiel
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Nom { get; set; } = string.Empty;

    public int QuantiteTotale { get; set; }

    /// <summary>Prix par unité et par réservation.</summary>
    public double TarifUnitaire { get; set; }

    public string Description { get; set; } = string.Empty;

    public override string ToString() => Id == 0 ? Nom : $"{Nom} ({QuantiteTotale} en stock)";
}
