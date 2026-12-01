using System.Globalization;
using System.Net;
using System.Text;
using JobTracker.Application.Dtos;

namespace JobTracker.Infrastructure.Alertes;

/// <summary>
/// Textes du récapitulatif quotidien (titre, version texte et HTML), communs au courriel et à ntfy. Fonctions
/// pures, testées seules. Les textes venus des sources sont toujours encodés dans le HTML.
/// </summary>
public static class MessageRecapitulatif
{
    /// <summary>Noms des mois écrits ici : le texte ne dépend pas des cultures installées sur le serveur (image Docker).</summary>
    private static readonly string[] Mois =
        ["janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre"];

    /// <summary>« 1er déc. : 2 relances, 1 étape du radar, 6 offres à postuler » (ou « rien à faire »).</summary>
    public static string Titre(RecapitulatifDto recap)
    {
        ArgumentNullException.ThrowIfNull(recap);
        var morceaux = new List<string>();
        Ajouter(morceaux, recap.RelancesDues.Count, "relance", "relances");
        Ajouter(morceaux, recap.EtapesRadar.Count, "étape du radar", "étapes du radar");
        Ajouter(morceaux, recap.CandidaturesAEnvoyer.Count, "candidature à envoyer", "candidatures à envoyer");
        Ajouter(morceaux, recap.NombreOffresAPostuler, "offre à postuler", "offres à postuler");
        var resume = morceaux.Count == 0 ? "rien à faire aujourd'hui" : string.Join(", ", morceaux);
        return $"Récapitulatif du {Jour(recap.Jour)} : {resume}";
    }

    /// <summary>Corps texte, section par section, du plus urgent au moins urgent.</summary>
    public static string CorpsTexte(RecapitulatifDto recap)
    {
        ArgumentNullException.ThrowIfNull(recap);
        var texte = new StringBuilder();
        foreach (var (titre, lignes) in Sections(recap))
        {
            texte.AppendLine(titre);
            foreach (var (principal, detail, url) in lignes)
            {
                texte.AppendLine(CultureInfo.InvariantCulture, $"- {principal} ({detail})");
                if (url is not null)
                {
                    texte.AppendLine(CultureInfo.InvariantCulture, $"  {url}");
                }
            }

            texte.AppendLine();
        }

        if (recap.EstVide)
        {
            texte.AppendLine("Rien n'attend de réponse aujourd'hui. Profitez-en pour noter une démarche dans le radar.");
        }

        return texte.ToString().TrimEnd();
    }

    /// <summary>Corps HTML du courriel.</summary>
    public static string CorpsHtml(RecapitulatifDto recap)
    {
        ArgumentNullException.ThrowIfNull(recap);
        var html = new StringBuilder();
        html.Append("<div style=\"font-family:Segoe UI,Arial,sans-serif;font-size:15px;color:#1b1f2e;max-width:640px\">");
        html.Append(CultureInfo.InvariantCulture, $"<h2 style=\"margin:0 0 4px;font-size:20px\">Votre récapitulatif du {Encoder(Jour(recap.Jour))}</h2>");
        html.Append("<p style=\"margin:0 0 20px;color:#5b6178\">Ce qui attend une action de votre part, du plus urgent au moins urgent.</p>");
        foreach (var (titre, lignes) in Sections(recap))
        {
            html.Append(CultureInfo.InvariantCulture, $"<h3 style=\"margin:22px 0 8px;font-size:16px\">{Encoder(titre)}</h3>");
            foreach (var (principal, detail, url) in lignes)
            {
                html.Append("<div style=\"border-left:3px solid #0071e3;padding:6px 0 6px 12px;margin:0 0 10px\">");
                html.Append(CultureInfo.InvariantCulture, $"<div style=\"font-weight:600\">{Encoder(principal)}</div>");
                html.Append(CultureInfo.InvariantCulture, $"<div style=\"color:#5b6178;font-size:14px\">{Encoder(detail)}</div>");
                if (url is not null)
                {
                    html.Append(CultureInfo.InvariantCulture, $"<a href=\"{Encoder(url)}\" style=\"color:#0058b0;font-size:14px;font-weight:600\">Voir l'offre</a>");
                }

                html.Append("</div>");
            }
        }

        if (recap.EstVide)
        {
            html.Append("<p>Rien n'attend de réponse aujourd'hui. Profitez-en pour noter une démarche dans le radar.</p>");
        }

        html.Append("<p style=\"color:#8a8fa6;font-size:12px;margin-top:24px\">Envoyé par JobTracker-AI après la collecte du matin. Réglages dans la section « Recapitulatif » de la configuration.</p>");
        html.Append("</div>");
        return html.ToString();
    }

    /// <summary>Lignes courtes pour une notification : les éléments les plus urgents d'abord.</summary>
    public static IReadOnlyList<string> LignesCourtes(RecapitulatifDto recap, int max)
    {
        ArgumentNullException.ThrowIfNull(recap);
        return Sections(recap)
            .SelectMany(s => s.Lignes.Select(l => $"{l.Principal} ({l.Detail})"))
            .Take(Math.Max(1, max))
            .ToList();
    }

    private static IEnumerable<(string Titre, IReadOnlyList<(string Principal, string Detail, string? Url)> Lignes)> Sections(RecapitulatifDto recap)
    {
        if (recap.RelancesDues.Count > 0)
        {
            yield return ("Relances à faire", recap.RelancesDues
                .Select(c => ($"Relancer {c.Entreprise} : {c.Titre}", c.Jours == 0 ? "prévue aujourd'hui" : $"prévue il y a {Jours(c.Jours)}", c.Url))
                .ToList());
        }

        if (recap.EtapesRadar.Count > 0)
        {
            yield return ("Radar d'embauche", recap.EtapesRadar
                .Select(e => ($"{e.Entreprise} : {e.Action}", e.JoursDeRetard == 0 ? "prévue aujourd'hui" : $"en retard de {Jours(e.JoursDeRetard)}", (string?)null))
                .ToList());
        }

        if (recap.CandidaturesAEnvoyer.Count > 0)
        {
            yield return ("Candidatures préparées, pas encore envoyées", recap.CandidaturesAEnvoyer
                .Select(c => ($"{c.Titre} chez {c.Entreprise}", c.Jours == 0 ? "préparée aujourd'hui" : $"préparée il y a {Jours(c.Jours)}", c.Url))
                .ToList());
        }

        if (recap.OffresAPostuler.Count > 0)
        {
            var titre = recap.NombreOffresAPostuler > recap.OffresAPostuler.Count
                ? $"Offres à {recap.ScoreMin} % ou plus sans candidature ({recap.OffresAPostuler.Count} meilleures sur {recap.NombreOffresAPostuler})"
                : $"Offres à {recap.ScoreMin} % ou plus sans candidature";
            yield return (titre, recap.OffresAPostuler
                .Select(o => ($"{o.Score} % · {o.Titre} chez {o.Entreprise}", Detail(o), (string?)o.Url))
                .ToList());
        }
    }

    private static string Detail(OffreRecapDto offre)
    {
        var morceaux = new List<string>();
        if (!string.IsNullOrWhiteSpace(offre.Lieu))
        {
            morceaux.Add(offre.Lieu.Trim());
        }

        if (offre.ModeTravail is { } mode)
        {
            morceaux.Add(MessageAlerte.Libelle(mode));
        }

        morceaux.Add(offre.JoursEnAttente == 0 ? "trouvée aujourd'hui" : $"trouvée il y a {Jours(offre.JoursEnAttente)}");
        return string.Join(", ", morceaux);
    }

    private static void Ajouter(List<string> morceaux, int nombre, string singulier, string pluriel)
    {
        if (nombre > 0)
        {
            morceaux.Add($"{nombre} {(nombre > 1 ? pluriel : singulier)}");
        }
    }

    private static string Jours(int jours) => jours > 1 ? $"{jours} jours" : "1 jour";

    private static string Jour(DateOnly jour) => $"{(jour.Day == 1 ? "1er" : jour.Day.ToString(CultureInfo.InvariantCulture))} {Mois[jour.Month - 1]}";

    private static string Encoder(string? texte) => WebUtility.HtmlEncode(texte ?? string.Empty);
}
