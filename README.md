# Réservation de salles

Application .NET MAUI de réservation de salles (Android, Windows).
Projet du cours **Développement d'application de bureau (IFM30739)** – Automne 2026.

## Équipe
- John
- Hamza

## Description
L'application permet de consulter les salles, de réserver une salle (et du matériel)
pour une date et une plage horaire, puis de gérer toutes les demandes depuis un écran
d'administration inspiré d'un back-office municipal.
Les données sont enregistrées dans une base **SQLite** locale (`reservations.db3`).

## Écrans
| # | Écran | Contenu | Contrôles principaux |
|---|-------|---------|----------------------|
| 1 | Tableau de bord | Salles disponibles, réservations, prochaine réservation, dernières réservations, taux d'occupation (anneau), suivi des demandes (en attente, montants, conventions) | FlexLayout, Border, GraphicsView, BindableLayout, Button |
| 2 | Liste des salles | Recherche, filtre « disponibles seulement », sélection d'une salle puis « Voir les détails » | Entry, Switch, CollectionView (grille adaptative), Image, Button |
| 3 | Détail d'une salle | Capacité, localisation, tarif, équipements, prochaines réservations de la salle | Label, Image, Button |
| 4 | Réservation (création / modification) | Salle, nom, courriel, date, plages libres seulement, matériel + quantité, répétition hebdomadaire, montant estimé | Entry, Picker, DatePicker, Stepper, Switch, Button |
| 5 | Gestion des réservations (remplace « Mes réservations ») | Onglets Salles / Matériel, recherche, filtres, séries, actions rapides, afficher / modifier / supprimer, pagination | CollectionView + DataTemplateSelector, Picker, Switch, Button |

## Fonctionnalités
- **Navigation** : menu Shell (hamburger sur téléphone, menu fixe sur ordinateur) et boutons entre les écrans.
- **Passage de paramètres** : `SalleId` passe de la liste au détail puis au formulaire (`IQueryAttributable`).
- **Validation** : nom, salle, plage obligatoires ; courriel valide ; date non passée ; salle occupée non réservable.
- **Conflits** : impossible de réserver une salle déjà prise sur une plage qui chevauche (ex. 08:00-12:00 et 10:00-11:00),
  ni plus de matériel que le stock disponible.
- **Modification** : une réservation se modifie depuis la gestion (menu du statut → Modifier).
- **Gestion (nouveau)** :
  - statut de chaque demande : *En attente*, *Approuvée*, *Refusée* (ou suppression) ;
  - paiement (payée / à payer, avec montant calculé) ;
  - documents joints (compteur) ;
  - étapes de la convention : *À générer → Envoyée au client → À signer (admin) → Signée* ;
  - état des lieux (EDL) d'entrée fait / à faire ;
  - séries hebdomadaires regroupées : *Tout approuver*, *Tout refuser*, *Détails* ;
  - recherche (nom, courriel, salle, matériel), filtres (statut, paiement) et pagination (5/10/20 par page).
- **Responsive** : 1 colonne de cartes sur téléphone, 2 ou 3 sur tablette, en paysage ou sur ordinateur.
- **Données de démonstration** : bouton en bas du tableau de bord pour remplir la base et tester la pagination.

## Lancer sur l'émulateur Android
1. Démarrer l'émulateur (Gestionnaire d'appareils Android).
2. Choisir la cible **net10.0-android** puis l'émulateur dans la liste des appareils.
3. Lancer (F5). La base est créée dans le dossier privé de l'application au premier démarrage.
