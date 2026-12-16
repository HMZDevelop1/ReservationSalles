using SQLite;

namespace ReservationSalles.Models;

public class Salle
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Nom { get; set; } = string.Empty;
    public int Capacite { get; set; }
    public string Localisation { get; set; } = string.Empty;
    public bool EstDisponible { get; set; }
    public string Description { get; set; } = string.Empty;

    // SQLite ne sait pas stocker une List<string> : on garde les équipements
    // dans une seule colonne texte, séparés par des points-virgules.
    public string EquipementsTexteBrut { get; set; } = string.Empty;

    // Phase 2 : tarif à l'heure (nouvelle colonne, vaut 0 pour les salles déjà en base)
    public double TarifHoraire { get; set; }

    [Ignore]
    public List<string> Equipements
    {
        get => (EquipementsTexteBrut ?? string.Empty)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
        set => EquipementsTexteBrut = string.Join(';', value);
    }

    [Ignore]
    public string TexteDisponibilite => EstDisponible ? "Disponible" : "Occupée";

    [Ignore]
    public Color CouleurDisponibilite => EstDisponible ? Color.FromArgb("#00C853") : Color.FromArgb("#FF1744");

    [Ignore]
    public string TexteCapacite => $"{Capacite} personnes";

    /// <summary>Tarif utilisé pour les calculs (25 $/h si aucun tarif n'est saisi)</summary>
    [Ignore]
    public double TarifEffectif => TarifHoraire > 0 ? TarifHoraire : 25;

    [Ignore]
    public string TexteTarif => $"{TarifEffectif:0.00} $ / heure";

    // Le Picker affiche ToString() : on y met le nom de la salle
    public override string ToString() => EstDisponible ? Nom : $"{Nom} (occupée)";
}
