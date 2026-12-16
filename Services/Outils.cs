using System.Globalization;

namespace ReservationSalles.Services;

/// <summary>Mise en forme des dates et des montants (en français, quelle que soit la langue de l'émulateur).</summary>
public static class Formats
{
    public static readonly CultureInfo Culture = new("fr-CA");

    public static string Date(DateTime date) => date.ToString("dd MMM yyyy", Culture);

    public static string DateCourte(DateTime date) => date.ToString("dd MMM", Culture);

    public static string Argent(double montant) => montant.ToString("0.00", Culture) + " $";
}

/// <summary>Plages horaires proposées et calculs associés.</summary>
public static class PlagesHoraires
{
    public static readonly List<string> Toutes = CreerListe();

    private static List<string> CreerListe()
    {
        var liste = new List<string>();
        for (int h = 8; h < 18; h++)
        {
            liste.Add($"{h:00}:00-{h + 1:00}:00");
        }

        liste.Add("08:00-12:00");
        liste.Add("13:00-17:00");
        liste.Add("08:00-17:00");
        return liste;
    }

    public static bool TryLire(string? plage, out TimeSpan debut, out TimeSpan fin)
    {
        debut = TimeSpan.Zero;
        fin = TimeSpan.Zero;
        if (string.IsNullOrWhiteSpace(plage))
        {
            return false;
        }

        string[] morceaux = plage.Split('-');
        return morceaux.Length == 2
            && TimeSpan.TryParse(morceaux[0].Trim(), CultureInfo.InvariantCulture, out debut)
            && TimeSpan.TryParse(morceaux[1].Trim(), CultureInfo.InvariantCulture, out fin)
            && fin > debut;
    }

    /// <summary>Durée de la plage en heures (1 h si la plage est illisible).</summary>
    public static double Heures(string? plage) =>
        TryLire(plage, out var debut, out var fin) ? (fin - debut).TotalHours : 1;

    /// <summary>Vrai si les deux plages se recouvrent (ex. 08:00-12:00 et 10:00-11:00).</summary>
    public static bool SeChevauchent(string? a, string? b)
    {
        if (!TryLire(a, out var d1, out var f1) || !TryLire(b, out var d2, out var f2))
        {
            return string.Equals(a, b, StringComparison.Ordinal);
        }

        return d1 < f2 && d2 < f1;
    }
}
