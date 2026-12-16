using System.ComponentModel;
using System.Runtime.CompilerServices;
using ReservationSalles.Models;

namespace ReservationSalles.ViewModels;

/// <summary>Classe de base : notification des changements de propriétés (MVVM).</summary>
public abstract class BaseViewModel : INotifyPropertyChanged
{
    private bool _estOccupe;

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool EstOccupe
    {
        get => _estOccupe;
        set => SetProperty(ref _estOccupe, value);
    }

    protected bool SetProperty<T>(ref T champ, T valeur, [CallerMemberName] string? nomPropriete = null)
    {
        if (EqualityComparer<T>.Default.Equals(champ, valeur))
        {
            return false;
        }

        champ = valeur;
        OnPropertyChanged(nomPropriete);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? nomPropriete = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nomPropriete));

    protected static Task AlerteAsync(string titre, string message) =>
        Shell.Current.DisplayAlertAsync(titre, message, "OK");
}

/// <summary>Élément affiché dans la liste de gestion (réservation seule ou série).</summary>
public abstract class ElementListe : BaseViewModel
{
}

/// <summary>Résumé d'une réservation (tableau de bord, détail d'une salle).</summary>
public class ResumeReservation
{
    public string Titre { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;

    public string Statut { get; init; } = string.Empty;

    public Color StatutFond { get; init; } = Colors.Transparent;

    public Color StatutCouleur { get; init; } = Colors.Black;

    public static ResumeReservation Creer(Reservation r, string titre)
    {
        string statut = Statuts.Normaliser(r.Statut);
        return new ResumeReservation
        {
            Titre = titre,
            Detail = $"{Services.Formats.Date(r.DateReservation)} · {r.PlageHoraire} · {r.NomUtilisateur}",
            Statut = statut,
            StatutFond = Couleurs.FondStatut(statut),
            StatutCouleur = Couleurs.TexteStatut(statut),
        };
    }
}

/// <summary>Couleurs des badges (statut, paiement, convention…).</summary>
public static class Couleurs
{
    public static readonly Color VertFond = Color.FromArgb("#E3F8EC");
    public static readonly Color VertTexte = Color.FromArgb("#0F7A3D");
    public static readonly Color RougeFond = Color.FromArgb("#FDE8EC");
    public static readonly Color RougeTexte = Color.FromArgb("#C4122F");
    public static readonly Color OrangeFond = Color.FromArgb("#FFF1DC");
    public static readonly Color OrangeTexte = Color.FromArgb("#A85F00");
    public static readonly Color JauneFond = Color.FromArgb("#FFF7CC");
    public static readonly Color JauneTexte = Color.FromArgb("#7A6200");
    public static readonly Color BleuFond = Color.FromArgb("#E0ECFF");
    public static readonly Color BleuTexte = Color.FromArgb("#0047D1");
    public static readonly Color NeutreFond = Color.FromArgb("#EEF1F7");
    public static readonly Color NeutreTexte = Color.FromArgb("#3D4A6B");
    public static readonly Color Principale = Color.FromArgb("#0057FF");
    public static readonly Color TexteFonce = Color.FromArgb("#0A0F2C");
    public static readonly Color TexteDiscret = Color.FromArgb("#5B6785");

    public static Color FondStatut(string? statut) => Statuts.Normaliser(statut) switch
    {
        Statuts.Approuvee => VertFond,
        Statuts.Refusee => RougeFond,
        _ => OrangeFond,
    };

    public static Color TexteStatut(string? statut) => Statuts.Normaliser(statut) switch
    {
        Statuts.Approuvee => VertTexte,
        Statuts.Refusee => RougeTexte,
        _ => OrangeTexte,
    };

    public static Color FondConvention(string? etape) => Conventions.Normaliser(etape) switch
    {
        Conventions.Signee => VertFond,
        Conventions.EnvoyeeClient => OrangeFond,
        Conventions.ASigner => JauneFond,
        _ => NeutreFond,
    };

    public static Color TexteConvention(string? etape) => Conventions.Normaliser(etape) switch
    {
        Conventions.Signee => VertTexte,
        Conventions.EnvoyeeClient => OrangeTexte,
        Conventions.ASigner => JauneTexte,
        _ => NeutreTexte,
    };
}
