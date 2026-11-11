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

    [Ignore]
    public List<string> Equipements
    {
        get => EquipementsTexteBrut
            .Split(';', StringSplitOptions.RemoveEmptyEntries)
            .ToList();
        set => EquipementsTexteBrut = string.Join(';', value);
    }

    [Ignore]
    public string TexteDisponibilite => EstDisponible ? "Disponible" : "Occupée";

    [Ignore]
    public Color CouleurDisponibilite => EstDisponible ? Color.FromArgb("#00C853") : Color.FromArgb("#FF1744");

    [Ignore]
    public string TexteCapacite => $"{Capacite} personnes";
}
