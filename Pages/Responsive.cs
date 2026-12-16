namespace ReservationSalles.Pages;

/// <summary>
/// Adapte le nombre de colonnes d'une CollectionView à la largeur de l'écran :
/// 1 colonne sur téléphone, 2 sur tablette ou en paysage, 3 sur grand écran.
/// </summary>
public static class Responsive
{
    public static void AjusterColonnes(CollectionView liste, double largeur, double largeurMinCarte)
    {
        if (largeur <= 0 || liste.ItemsLayout is not GridItemsLayout grille)
        {
            return;
        }

        int colonnes = Math.Clamp((int)(largeur / largeurMinCarte), 1, 3);
        if (grille.Span != colonnes)
        {
            grille.Span = colonnes;
        }
    }
}

/// <summary>Choisit le modèle de carte : réservation seule ou série.</summary>
public class SelecteurModeleReservation : DataTemplateSelector
{
    public DataTemplate? ModeleReservation { get; set; }

    public DataTemplate? ModeleSerie { get; set; }

    protected override DataTemplate OnSelectTemplate(object item, BindableObject container) =>
        (item is ViewModels.LigneSerieViewModel ? ModeleSerie : ModeleReservation)!;
}
