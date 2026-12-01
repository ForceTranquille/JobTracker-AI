using System.Net.Http.Headers;
using System.Net.Http.Json;
using JobTracker.Application.Abstractions.Alertes;
using JobTracker.Application.Dtos;
using Microsoft.Extensions.Options;

namespace JobTracker.Infrastructure.Alertes;

/// <summary>
/// Envoie l'alerte en notification push avec ntfy (publication JSON : accents pris en charge dans le titre).
/// </summary>
public sealed class CanalNtfy(HttpClient client, IOptions<OptionsNtfy> options) : ICanalAlerte
{
    /// <summary>Nom du canal.</summary>
    public const string NomCanal = "ntfy";

    /// <summary>Nombre maximal de boutons « Ouvrir » (limite de ntfy).</summary>
    public const int MaxActions = 3;

    /// <summary>Nombre maximal de lignes du récapitulatif dans une notification.</summary>
    public const int MaxLignesRecapitulatif = 8;

    /// <inheritdoc />
    public string Nom => NomCanal;

    /// <inheritdoc />
    public Task EnvoyerAsync(IReadOnlyList<OffreAlerte> offres, int seuil, CancellationToken cancellationToken) =>
        PublierAsync(ConstruireCharge(offres, seuil, options.Value.Sujet), cancellationToken);

    /// <inheritdoc />
    public Task EnvoyerRecapitulatifAsync(RecapitulatifDto recapitulatif, CancellationToken cancellationToken) =>
        PublierAsync(ConstruireChargeRecapitulatif(recapitulatif, options.Value.Sujet), cancellationToken);

    /// <summary>
    /// Charge JSON du récapitulatif : titre, les éléments les plus urgents (au plus <see cref="MaxLignesRecapitulatif"/>),
    /// priorité normale, clic vers la meilleure offre s'il y en a une.
    /// </summary>
    public static Dictionary<string, object> ConstruireChargeRecapitulatif(RecapitulatifDto recapitulatif, string sujet)
    {
        ArgumentNullException.ThrowIfNull(recapitulatif);
        var lignes = MessageRecapitulatif.LignesCourtes(recapitulatif, MaxLignesRecapitulatif);
        var charge = new Dictionary<string, object>
        {
            ["topic"] = sujet.Trim(),
            ["title"] = MessageRecapitulatif.Titre(recapitulatif),
            ["message"] = recapitulatif.EstVide ? "Rien n'attend de réponse aujourd'hui." : string.Join("\n", lignes),
            ["priority"] = 3,
            ["tags"] = new[] { "clipboard" },
        };
        if (recapitulatif.OffresAPostuler.FirstOrDefault() is { } meilleure)
        {
            charge["click"] = meilleure.Url;
        }

        return charge;
    }

    private async Task PublierAsync(Dictionary<string, object> charge, CancellationToken cancellationToken)
    {
        var configuration = options.Value;
        using var requete = new HttpRequestMessage(HttpMethod.Post, string.Empty)
        {
            Content = JsonContent.Create(charge),
        };

        if (!string.IsNullOrWhiteSpace(configuration.Jeton))
        {
            requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", configuration.Jeton.Trim());
        }

        using var reponse = await client.SendAsync(requete, cancellationToken);
        if (!reponse.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"ntfy a répondu {(int)reponse.StatusCode} ({reponse.ReasonPhrase}).");
        }
    }

    /// <summary>
    /// Charge JSON de ntfy : titre, une ligne par offre, priorité haute dès 90 %, clic vers la meilleure offre et
    /// un bouton par offre (au plus <see cref="MaxActions"/>).
    /// </summary>
    public static Dictionary<string, object> ConstruireCharge(IReadOnlyList<OffreAlerte> offres, int seuil, string sujet)
    {
        ArgumentNullException.ThrowIfNull(offres);
        if (offres.Count == 0)
        {
            throw new ArgumentException("Une alerte contient au moins une offre.", nameof(offres));
        }

        var meilleure = offres.MaxBy(o => o.Score)!;
        return new Dictionary<string, object>
        {
            ["topic"] = sujet.Trim(),
            ["title"] = MessageAlerte.Titre(offres, seuil),
            ["message"] = string.Join("\n", offres.Select(MessageAlerte.Ligne)),
            ["priority"] = meilleure.Score >= 90 ? 4 : 3,
            ["tags"] = new[] { "briefcase" },
            ["click"] = meilleure.Url,
            ["actions"] = offres
                .Take(MaxActions)
                .Select(o => new Dictionary<string, object>
                {
                    ["action"] = "view",
                    ["label"] = $"{o.Score} % · {Tronquer(o.Titre, 28)}",
                    ["url"] = o.Url,
                })
                .ToArray(),
        };
    }

    private static string Tronquer(string texte, int longueur)
        => texte.Length <= longueur ? texte : string.Concat(texte.AsSpan(0, longueur - 1), "…");
}
