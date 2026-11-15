using System.Diagnostics;
using System.Runtime.CompilerServices;
using ReservationSalles.Models;
using SQLite;

namespace ReservationSalles.Services;

/// <summary>
/// Service d'accès à la base SQLite (salles et réservations).
/// Remplace l'ancien CarnetSalles qui gardait tout en mémoire.
/// </summary>
public class BaseSalles
{
    private const string NomFichier = "reservations.db3";

    private SQLiteAsyncConnection? _connexion;
    private Task? _initialisation;

    // Dossier racine du projet (celui qui contient le .csproj), calculé à la compilation.
    // Ce fichier est dans /Services, donc la racine = dossier parent.
    private static string RacineProjet([CallerFilePath] string cheminSource = "")
        => Path.GetDirectoryName(Path.GetDirectoryName(cheminSource))!;

    private static string CheminBase =>
#if WINDOWS && DEBUG
        // Développement sous Windows : la base est directement à la racine du projet
        Path.Combine(RacineProjet(), NomFichier);
#else
        // Android / iOS / Release : dossier de données de l'application
        Path.Combine(FileSystem.AppDataDirectory, NomFichier);
#endif

    /// <summary>
    /// Ouvre la base, crée les tables et ajoute les données de départ au premier lancement
    /// </summary>
    private async Task<SQLiteAsyncConnection> ObtenirConnexionAsync()
    {
        _initialisation ??= InitialiserAsync();
        await _initialisation;
        return _connexion!;
    }

    private async Task InitialiserAsync()
    {
        Debug.WriteLine($"[ReservationSalles] Base de données utilisée : {CheminBase}");
        var connexion = new SQLiteAsyncConnection(CheminBase);

        await connexion.CreateTableAsync<Salle>();
        await connexion.CreateTableAsync<Reservation>();

        // Données de départ seulement si la table est vide
        if (await connexion.Table<Salle>().CountAsync() == 0)
        {
            await connexion.InsertAllAsync(SallesInitiales());

            await connexion.InsertAsync(new Reservation
            {
                SalleId = 1,
                NomUtilisateur = "Jean Dupont",
                DateReservation = DateTime.Now.AddDays(1),
                PlageHoraire = "14:00-15:30"
            });
        }

        _connexion = connexion;
    }

    private static List<Salle> SallesInitiales() => new()
    {
        new Salle
        {
            Nom = "Salle de Conférence A",
            Capacite = 50,
            Localisation = "Bâtiment A - 3ème étage",
            EstDisponible = true,
            Equipements = new List<string> { "Projecteur", "Tableau blanc", "Système audio" }
        },
        new Salle
        {
            Nom = "Salle de Réunion B",
            Capacite = 20,
            Localisation = "Bâtiment B - 2ème étage",
            EstDisponible = true,
            Equipements = new List<string> { "Table de conférence", "Écran TV 55\"" }
        },
        new Salle
        {
            Nom = "Amphithéâtre C",
            Capacite = 150,
            Localisation = "Bâtiment C - 1er étage",
            EstDisponible = false,
            Equipements = new List<string> { "Projecteur 4K", "Système sonore professionnel", "Estrade", "Éclairage LED" }
        },
        new Salle
        {
            Nom = "Salle Informatique D",
            Capacite = 30,
            Localisation = "Bâtiment A - 1er étage",
            EstDisponible = true,
            Equipements = new List<string> { "15 Ordinateurs", "Réseau haute vitesse", "Tableau interactif" }
        },
        new Salle
        {
            Nom = "Atelier E",
            Capacite = 40,
            Localisation = "Bâtiment D - Rez-de-chaussée",
            EstDisponible = true,
            Equipements = new List<string> { "Établis", "Outils de travail", "Rangements" }
        }
    };

    /// <summary>
    /// Retourne toutes les salles
    /// </summary>
    public async Task<List<Salle>> ObtenirSallesAsync()
    {
        var connexion = await ObtenirConnexionAsync();
        return await connexion.Table<Salle>().ToListAsync();
    }

    /// <summary>
    /// Retourne une salle selon son identifiant (null si elle n'existe pas)
    /// </summary>
    public async Task<Salle?> ObtenirSalleAsync(int id)
    {
        var connexion = await ObtenirConnexionAsync();
        return await connexion.Table<Salle>().Where(s => s.Id == id).FirstOrDefaultAsync();
    }

    /// <summary>
    /// Retourne le nombre total de réservations
    /// </summary>
    public async Task<int> CompterReservationsAsync()
    {
        var connexion = await ObtenirConnexionAsync();
        return await connexion.Table<Reservation>().CountAsync();
    }

    /// <summary>
    /// Indique si la salle est déjà réservée à cette date et pour cette plage horaire.
    /// En modification, reservationIdAIgnorer permet d'ignorer la réservation modifiée.
    /// </summary>
    public async Task<bool> PlageDejaReserveeAsync(
        int salleId, DateTime date, string plageHoraire, int? reservationIdAIgnorer = null)
    {
        var connexion = await ObtenirConnexionAsync();

        var reservations = await connexion.Table<Reservation>()
            .Where(r => r.SalleId == salleId && r.PlageHoraire == plageHoraire)
            .ToListAsync();

        return reservations.Any(r =>
            r.DateReservation.Date == date.Date && r.Id != reservationIdAIgnorer);
    }

    /// <summary>
    /// Retourne les plages horaires déjà réservées pour une salle à une date donnée.
    /// En modification, reservationIdAIgnorer permet d'ignorer la réservation modifiée.
    /// </summary>
    public async Task<List<string>> ObtenirPlagesReserveesAsync(
        int salleId, DateTime date, int? reservationIdAIgnorer = null)
    {
        var connexion = await ObtenirConnexionAsync();

        var reservations = await connexion.Table<Reservation>()
            .Where(r => r.SalleId == salleId)
            .ToListAsync();

        return reservations
            .Where(r => r.DateReservation.Date == date.Date && r.Id != reservationIdAIgnorer)
            .Select(r => r.PlageHoraire)
            .ToList();
    }

    /// <summary>
    /// Ajoute une réservation dans la base
    /// </summary>
    public async Task AjouterReservationAsync(Reservation reservation)
    {
        var connexion = await ObtenirConnexionAsync();
        await connexion.InsertAsync(reservation);
    }

    /// <summary>
    /// Retourne toutes les réservations (avec le nom de la salle), de la plus proche à la plus lointaine
    /// </summary>
    public async Task<List<Reservation>> ObtenirReservationsAsync()
    {
        var connexion = await ObtenirConnexionAsync();

        var reservations = await connexion.Table<Reservation>().ToListAsync();
        var salles = await connexion.Table<Salle>().ToListAsync();

        foreach (var reservation in reservations)
        {
            reservation.NomSalle = salles
                .FirstOrDefault(s => s.Id == reservation.SalleId)?.Nom ?? "Salle inconnue";
        }

        return reservations
            .OrderBy(r => r.DateReservation.Date)
            .ThenBy(r => r.PlageHoraire)
            .ToList();
    }

    /// <summary>
    /// Retourne une réservation selon son identifiant (null si elle n'existe pas)
    /// </summary>
    public async Task<Reservation?> ObtenirReservationAsync(int id)
    {
        var connexion = await ObtenirConnexionAsync();
        return await connexion.Table<Reservation>().Where(r => r.Id == id).FirstOrDefaultAsync();
    }

    /// <summary>
    /// Enregistre les modifications d'une réservation existante
    /// </summary>
    public async Task ModifierReservationAsync(Reservation reservation)
    {
        var connexion = await ObtenirConnexionAsync();
        await connexion.UpdateAsync(reservation);
    }

    /// <summary>
    /// Supprime une réservation de la base
    /// </summary>
    public async Task SupprimerReservationAsync(Reservation reservation)
    {
        var connexion = await ObtenirConnexionAsync();
        await connexion.DeleteAsync(reservation);
    }
}
