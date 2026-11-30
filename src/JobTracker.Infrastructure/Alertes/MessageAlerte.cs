using System.Globalization;
using System.Net;
using System.Text;
using JobTracker.Application.Abstractions.Alertes;
using JobTracker.Domain.Enums;

namespace JobTracker.Infrastructure.Alertes;

/// <summary>
/// Textes communs aux canaux d'alerte (titre, lignes, version HTML du courriel). Fonctions pures, testées seules.
/// </summary>
public static class MessageAlerte
{
    /// <summary>Titre de l'alerte, ex. « 3 nouvelles offres à 80 % ou plus ».</summary>
    public static string Titre(IReadOnlyList<OffreAlerte> offres, int seuil)
    {
        ArgumentNullException.ThrowIfNull(offres);
        return offres.Count == 1
            ? $"1 nouvelle offre à {seuil} % ou plus : {offres[0].Score} %"
            : $"{offres.Count} nouvelles offres à {seuil} % ou plus";
    }

    /// <summary>Ligne d'une offre, ex. « 92 % · Développeur .NET · Desjardins · Montréal · hybride ».</summary>
    public static string Ligne(OffreAlerte offre)
    {
        ArgumentNullException.ThrowIfNull(offre);
        var morceaux = new List<string> { $"{offre.Score} %", offre.Titre, offre.NomEntreprise };
        if (!string.IsNullOrWhiteSpace(offre.Lieu))
        {
            morceaux.Add(offre.Lieu.Trim());
        }

        if (offre.ModeTravail is { } mode)
        {
            morceaux.Add(Libelle(mode));
        }

        return string.Join(" · ", morceaux);
    }

    /// <summary>Corps texte : une ligne par offre suivie de son lien.</summary>
    public static string CorpsTexte(IReadOnlyList<OffreAlerte> offres, int seuil)
    {
        ArgumentNullException.ThrowIfNull(offres);
        var texte = new StringBuilder();
        texte.AppendLine(CultureInfo.InvariantCulture, $"JobTracker-AI a trouvé des offres à {seuil} % ou plus de correspondance avec votre profil.");
        texte.AppendLine();
        foreach (var offre in offres)
        {
            texte.AppendLine(Ligne(offre));
            texte.AppendLine(offre.Url);
            texte.AppendLine();
        }

        return texte.ToString().TrimEnd();
    }

    /// <summary>Corps HTML du courriel (textes encodés : aucun HTML venu des sources n'est interprété).</summary>
    public static string CorpsHtml(IReadOnlyList<OffreAlerte> offres, int seuil)
    {
        ArgumentNullException.ThrowIfNull(offres);
        var html = new StringBuilder();
        html.Append("<div style=\"font-family:Segoe UI,Arial,sans-serif;font-size:15px;color:#1b1f2e;max-width:640px\">");
        html.Append(CultureInfo.InvariantCulture, $"<h2 style=\"margin:0 0 6px;font-size:20px\">{Encoder(Titre(offres, seuil))}</h2>");
        html.Append("<p style=\"margin:0 0 18px;color:#5b6178\">Les meilleures correspondances de la collecte, triées par score.</p>");
        foreach (var offre in offres)
        {
            var couleur = offre.Score >= 90 ? "#1f9d63" : "#5b63e6";
            var details = new List<string> { offre.NomEntreprise };
            if (!string.IsNullOrWhiteSpace(offre.Lieu))
            {
                details.Add(offre.Lieu.Trim());
            }

            if (offre.ModeTravail is { } mode)
            {
                details.Add(Libelle(mode));
            }

            details.Add(offre.Source);
            html.Append("<div style=\"border:1px solid #e3e5ef;border-radius:10px;padding:14px 16px;margin:0 0 12px\">");
            html.Append(CultureInfo.InvariantCulture, $"<span style=\"display:inline-block;background:{couleur};color:#fff;font-weight:700;border-radius:999px;padding:2px 10px;font-size:13px\">{offre.Score} %</span>");
            html.Append(CultureInfo.InvariantCulture, $"<div style=\"font-weight:600;font-size:16px;margin:8px 0 2px\">{Encoder(offre.Titre)}</div>");
            html.Append(CultureInfo.InvariantCulture, $"<div style=\"color:#5b6178;font-size:14px\">{Encoder(string.Join(" · ", details))}</div>");
            html.Append(CultureInfo.InvariantCulture, $"<a href=\"{Encoder(offre.Url)}\" style=\"display:inline-block;margin-top:10px;color:#5b63e6;font-weight:600\">Voir l'offre →</a>");
            html.Append("</div>");
        }

        html.Append("<p style=\"color:#8a8fa6;font-size:12px;margin-top:18px\">Envoyé par JobTracker-AI. Seuil et canaux réglables dans la section « Alertes » de la configuration.</p>");
        html.Append("</div>");
        return html.ToString();
    }

    /// <summary>Libellé français du mode de travail.</summary>
    public static string Libelle(ModeTravail mode) => mode switch
    {
        ModeTravail.Presentiel => "présentiel",
        ModeTravail.Hybride => "hybride",
        ModeTravail.Teletravail => "télétravail",
        _ => mode.ToString(),
    };

    private static string Encoder(string? texte) => WebUtility.HtmlEncode(texte ?? string.Empty);
}
