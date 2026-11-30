using System.Net.Http.Headers;
using System.Net.Http.Json;
using JobTracker.Application.Abstractions.Alertes;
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

    /// <inheritdoc />
    public string Nom => NomCanal;

    /// <inheritdoc />
    public async Task EnvoyerAsync(IReadOnlyList<OffreAlerte> offres, int seuil, CancellationToken cancellationToken)
    {
        var configuration = options.Value;
        using var requete = new HttpRequestMessage(HttpMethod.Post, string.Empty)
        {
            Content = JsonContent.Create(ConstruireCharge(offres, seuil, configuration.Sujet)),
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
