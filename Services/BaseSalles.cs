using System.Diagnostics;
using System.Runtime.CompilerServices;
using ReservationSalles.Models;
using SQLite;

namespace ReservationSalles.Services;

/// <summary>
/// Service d'accès à la base SQLite (salles, réservations et matériel).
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

        // CreateTable ajoute les colonnes manquantes sans effacer les données existantes
        await connexion.CreateTableAsync<Salle>();
        await connexion.CreateTableAsync<Reservation>();
        await connexion.CreateTableAsync<Materiel>();

        // Données de départ seulement si la table est vide
        if (await connexion.Table<Salle>().CountAsync() == 0)
        {
            await connexion.InsertAllAsync(SallesInitiales());

            await connexion.InsertAsync(new Reservation
            {
                SalleId = 1,
                NomUtilisateur = "Jean Dupont",
                DateReservation = DateTime.Today.AddDays(1),
                PlageHoraire = "14:00-15:00",
                Statut = Statuts.EnAttente,
                Montant = 40,
            });
        }

        if (await connexion.Table<Materiel>().CountAsync() == 0)
        {
            await connexion.InsertAllAsync(MaterielsInitiaux());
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
            TarifHoraire = 40,
            Equipements = new List<string> { "Projecteur", "Tableau blanc", "Système audio" }
        },
        new Salle
        {
            Nom = "Salle de Réunion B",
            Capacite = 20,
            Localisation = "Bâtiment B - 2ème étage",
            EstDisponible = true,
            TarifHoraire = 25,
            Equipements = new List<string> { "Table de conférence", "Écran TV 55\"" }
        },
        new Salle
        {
            Nom = "Amphithéâtre C",
            Capacite = 150,
            Localisation = "Bâtiment C - 1er étage",
            EstDisponible = false,
            TarifHoraire = 90,
            Equipements = new List<string> { "Projecteur 4K", "Système sonore professionnel", "Estrade", "Éclairage LED" }
        },
        new Salle
        {
            Nom = "Salle Informatique D",
            Capacite = 30,
            Localisation = "Bâtiment A - 1er étage",
            EstDisponible = true,
            TarifHoraire = 35,
            Equipements = new List<string> { "15 Ordinateurs", "Réseau haute vitesse", "Tableau interactif" }
        },
        new Salle
        {
            Nom = "Atelier E",
            Capacite = 40,
            Localisation = "Bâtiment D - Rez-de-chaussée",
            EstDisponible = true,
            TarifHoraire = 30,
            Equipements = new List<string> { "Établis", "Outils de travail", "Rangements" }
        }
    };

    private static List<Materiel> MaterielsInitiaux() => new()
    {
        new Materiel { Nom = "Projecteur portable", QuantiteTotale = 3, TarifUnitaire = 15, Description = "Projecteur HDMI avec câble" },
        new Materiel { Nom = "Chaises pliantes", QuantiteTotale = 80, TarifUnitaire = 1, Description = "Chaises supplémentaires" },
        new Materiel { Nom = "Micro sans fil", QuantiteTotale = 4, TarifUnitaire = 10, Description = "Micro main avec récepteur" },
        new Materiel { Nom = "Tableau mobile", QuantiteTotale = 2, TarifUnitaire = 5, Description = "Tableau blanc sur roulettes" },
        new Materiel { Nom = "Sono portable", QuantiteTotale = 2, TarifUnitaire = 30, Description = "Enceinte + table de mixage" },
    };

    // ======================= Salles =======================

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

    // ======================= Matériel =======================

    /// <summary>
    /// Retourne tout le matériel prêtable
    /// </summary>
    public async Task<List<Materiel>> ObtenirMaterielsAsync()
    {
        var connexion = await ObtenirConnexionAsync();
        var materiels = await connexion.Table<Materiel>().ToListAsync();
        return materiels.OrderBy(m => m.Nom).ToList();
    }

    /// <summary>
    /// Quantité encore disponible d'un matériel pour une date et une plage horaire
    /// </summary>
    public async Task<int> QuantiteMaterielDisponibleAsync(
        Materiel materiel, DateTime date, string plageHoraire, int? reservationIdAIgnorer = null)
    {
        var connexion = await ObtenirConnexionAsync();
        var reservations = await connexion.Table<Reservation>()
            .Where(r => r.MaterielId == materiel.Id)
            .ToListAsync();

        int dejaPris = reservations
            .Where(r => r.DateReservation.Date == date.Date
                        && r.Id != reservationIdAIgnorer
                        && Statuts.Normaliser(r.Statut) != Statuts.Refusee
                        && PlagesHoraires.SeChevauchent(r.PlageHoraire, plageHoraire))
            .Sum(r => r.QuantiteMateriel);

        return Math.Max(0, materiel.QuantiteTotale - dejaPris);
    }

    // ======================= Réservations =======================

    /// <summary>
    /// Retourne le nombre total de réservations
    /// </summary>
    public async Task<int> CompterReservationsAsync()
    {
        var connexion = await ObtenirConnexionAsync();
        return await connexion.Table<Reservation>().CountAsync();
    }

    /// <summary>
    /// Indique si la salle est déjà réservée à cette date sur une plage qui CHEVAUCHE celle demandée
    /// (ex. 08:00-12:00 bloque 10:00-11:00). Les réservations refusées ne bloquent pas.
    /// En modification, reservationIdAIgnorer permet d'ignorer la réservation modifiée.
    /// </summary>
    public async Task<bool> PlageDejaReserveeAsync(
        int salleId, DateTime date, string plageHoraire, int? reservationIdAIgnorer = null)
    {
        var plagesPrises = await ObtenirPlagesReserveesAsync(salleId, date, reservationIdAIgnorer);
        return plagesPrises.Any(p => PlagesHoraires.SeChevauchent(p, plageHoraire));
    }

    /// <summary>
    /// Retourne les plages horaires déjà réservées (non refusées) pour une salle à une date donnée.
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
            .Where(r => r.DateReservation.Date == date.Date
                        && r.Id != reservationIdAIgnorer
                        && Statuts.Normaliser(r.Statut) != Statuts.Refusee)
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
    /// Ajoute plusieurs réservations d'un coup (série hebdomadaire)
    /// </summary>
    public async Task AjouterReservationsAsync(IEnumerable<Reservation> reservations)
    {
        var connexion = await ObtenirConnexionAsync();
        await connexion.InsertAllAsync(reservations);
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
    /// Retourne les réservations d'une salle
    /// </summary>
    public async Task<List<Reservation>> ObtenirReservationsSalleAsync(int salleId)
    {
        var connexion = await ObtenirConnexionAsync();
        return await connexion.Table<Reservation>().Where(r => r.SalleId == salleId).ToListAsync();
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

    /// <summary>
    /// Montant d'une réservation : durée × tarif de la salle + matériel
    /// </summary>
    public static double CalculerMontant(Salle salle, string plageHoraire, Materiel? materiel, int quantite)
    {
        double montant = PlagesHoraires.Heures(plageHoraire) * salle.TarifEffectif;
        if (materiel is not null && materiel.Id > 0)
        {
            montant += quantite * materiel.TarifUnitaire;
        }

        return Math.Round(montant, 2);
    }

    /// <summary>
    /// Ajoute une vingtaine de réservations variées pour tester les filtres, la pagination et les séries
    /// </summary>
    public async Task<int> AjouterDonneesDemoAsync()
    {
        var connexion = await ObtenirConnexionAsync();
        var salles = (await connexion.Table<Salle>().ToListAsync()).Where(s => s.EstDisponible).ToList();
        var materiels = await connexion.Table<Materiel>().ToListAsync();
        if (salles.Count == 0)
        {
            return 0;
        }

        (string Nom, string Email)[] clients =
        {
            ("Marie Tremblay", "marie.tremblay@exemple.ca"),
            ("Karim Benali", "karim.benali@exemple.ca"),
            ("Sophie Gagnon", "sophie.gagnon@exemple.ca"),
            ("Lucas Roy", "lucas.roy@exemple.ca"),
            ("Aïcha Diallo", "aicha.diallo@exemple.ca"),
            ("Olivier Côté", "olivier.cote@exemple.ca"),
        };
        string[] statuts = { Statuts.Approuvee, Statuts.EnAttente, Statuts.Approuvee, Statuts.Refusee, Statuts.EnAttente, Statuts.Approuvee, Statuts.Approuvee };
        string[] plages = { "08:00-12:00", "13:00-17:00", "10:00-11:00", "14:00-15:00", "09:00-10:00", "16:00-17:00" };

        var liste = new List<Reservation>();
        for (int i = 0; i < 18; i++)
        {
            var salle = salles[i % salles.Count];
            var client = clients[i % clients.Length];
            string plage = plages[i % plages.Length];
            Materiel? materiel = (i % 4 == 1 && materiels.Count > 0) ? materiels[i % materiels.Count] : null;
            int quantite = materiel is null ? 0 : 1 + (i % 2);

            liste.Add(new Reservation
            {
                SalleId = salle.Id,
                NomUtilisateur = client.Nom,
                Email = client.Email,
                DateReservation = DateTime.Today.AddDays(i - 5),
                PlageHoraire = plage,
                Statut = statuts[i % statuts.Length],
                EstPayee = i % 3 == 0,
                NbDocuments = i % 4,
                StatutConvention = Conventions.Toutes[i % Conventions.Toutes.Length],
                EdlEntreeFait = i % 2 == 0,
                MaterielId = materiel?.Id ?? 0,
                QuantiteMateriel = quantite,
                Montant = CalculerMontant(salle, plage, materiel, quantite),
            });
        }

        // Une série hebdomadaire de 3 occurrences
        string serie = Guid.NewGuid().ToString("N");
        var salleSerie = salles[0];
        for (int k = 0; k < 3; k++)
        {
            liste.Add(new Reservation
            {
                SalleId = salleSerie.Id,
                NomUtilisateur = "Club de lecture",
                Email = "club.lecture@exemple.ca",
                DateReservation = DateTime.Today.AddDays(3 + (7 * k)),
                PlageHoraire = "17:00-18:00",
                Statut = k == 0 ? Statuts.Approuvee : Statuts.EnAttente,
                StatutConvention = Conventions.AGenerer,
                SerieId = serie,
                Montant = CalculerMontant(salleSerie, "17:00-18:00", null, 0),
            });
        }

        await connexion.InsertAllAsync(liste);
        return liste.Count;
    }
}
