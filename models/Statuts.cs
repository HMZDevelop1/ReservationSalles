namespace ReservationSalles.Models;

/// <summary>Statuts possibles d'une réservation.</summary>
public static class Statuts
{
    public const string EnAttente = "En attente";
    public const string Approuvee = "Approuvée";
    public const string Refusee = "Refusée";

    /// <summary>Les anciennes réservations (sans statut) sont considérées « En attente ».</summary>
    public static string Normaliser(string? statut) =>
        string.IsNullOrWhiteSpace(statut) ? EnAttente : statut;
}

/// <summary>Étapes de la convention de location.</summary>
public static class Conventions
{
    public const string AGenerer = "À générer";
    public const string EnvoyeeClient = "Envoyée au client";
    public const string ASigner = "À signer (admin)";
    public const string Signee = "Signée";

    public static readonly string[] Toutes = { AGenerer, EnvoyeeClient, ASigner, Signee };

    public static string Normaliser(string? etape) =>
        string.IsNullOrWhiteSpace(etape) ? AGenerer : etape;
}
