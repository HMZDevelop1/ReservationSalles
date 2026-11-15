namespace ReservationSalles.Pages;

/// <summary>
/// Dessine l'anneau du taux d'occupation (cercle gris + arc orange)
/// </summary>
public class RingDrawable : IDrawable
{
    public float Ratio { get; set; }

    public void Draw(ICanvas canvas, RectF zone)
    {
        const float epaisseur = 16f;
        var taille = Math.Min(zone.Width, zone.Height) - epaisseur;
        var x = (zone.Width - taille) / 2;
        var y = (zone.Height - taille) / 2;

        canvas.StrokeSize = epaisseur;
        canvas.StrokeLineCap = LineCap.Round;

        // Cercle de fond
        canvas.StrokeColor = Colors.Gray.WithAlpha(0.25f);
        canvas.DrawEllipse(x, y, taille, taille);

        // Arc orange : part du haut et tourne dans le sens horaire
        var ratio = Math.Clamp(Ratio, 0f, 0.999f);
        if (ratio <= 0f) return;

        canvas.StrokeColor = Color.FromArgb("#FF8A1F");
        canvas.DrawArc(x, y, taille, taille, 90, 90 - 360 * ratio, true, false);
    }
}
