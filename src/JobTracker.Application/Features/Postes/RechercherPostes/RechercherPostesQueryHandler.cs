using JobTracker.Application.Abstractions.Offres;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Referentiels;
using JobTracker.Domain.Services;
using MediatR;
using Microsoft.Extensions.Logging;

namespace JobTracker.Application.Features.Postes.RechercherPostes;

/// <summary>
/// Cherche des postes dans une province, ou dans les treize provinces et territoires. Rien n'est enregistré.
/// </summary>
/// <remarks>
/// <para>
/// Chaque province est interrogée à part : une seule recherche « Canada » ne renverrait presque que l'Ontario.
/// Dans l'ensemble du pays, un intitulé par langue suffit (16 appels par source au plus, sous la limite gratuite
/// d'Adzuna de 25 par minute) ; dans une seule province, jusqu'à trois intitulés sont cherchés.
/// </para>
/// <para>
/// Les sources sont interrogées en parallèle. Une source en échec est signalée une fois et abandonnée ; les postes
/// qu'elle a déjà donnés sont gardés.
/// </para>
/// </remarks>
public sealed class RechercherPostesQueryHandler(
    IEnumerable<IFournisseurOffres> fournisseurs,
    ILogger<RechercherPostesQueryHandler> logger) : IRequestHandler<RechercherPostesQuery, RecherchePostesDto>
{
    /// <summary>Ancienneté maximale des offres (jours).</summary>
    public const int JoursMax = 30;

    /// <summary>Offres demandées par appel dans une seule province.</summary>
    public const int OffresUneProvince = 50;

    /// <summary>Offres demandées par appel dans tout le pays.</summary>
    public const int OffresToutLePays = 25;

    /// <summary>Intitulés cherchés au plus dans une seule province.</summary>
    public const int IntitulesMax = 3;

    /// <inheritdoc />
    public async Task<RecherchePostesDto> Handle(RechercherPostesQuery request, CancellationToken cancellationToken)
    {
        var recherches = Planifier(request);
        var nombre = ProvincesCanada.Trouver(request.Province) is null ? OffresToutLePays : OffresUneProvince;

        var parSource = await Task.WhenAll(fournisseurs
            .Where(f => f.PrendEnCharge(PaysRecherche.ParDefaut))
            .Select(f => InterrogerAsync(f, recherches, nombre, cancellationToken)));

        var postes = new List<PosteTrouveDto>();
        var cles = new HashSet<string>(StringComparer.Ordinal);
        var liens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (source, province, offre) in parSource.SelectMany(s => s.Trouvailles))
        {
            // Les sources débordent parfois sur la province voisine : le lieu de l'offre fait foi s'il la nomme.
            var reelle = ProvincesCanada.Deduire(offre.Lieu) ?? province;
            if (!string.IsNullOrWhiteSpace(request.Province) && reelle.Code != province.Code)
            {
                continue;
            }

            var cle = $"{source}:{offre.IdExterne.Trim()}";
            if (cles.Add(cle) && liens.Add(offre.Url.Trim()))
            {
                postes.Add(new PosteTrouveDto(
                    cle,
                    offre.Titre.Trim(),
                    string.IsNullOrWhiteSpace(offre.NomEntreprise) ? null : offre.NomEntreprise.Trim(),
                    offre.Lieu?.Trim(),
                    reelle.Code,
                    offre.Url,
                    offre.Extrait,
                    offre.DatePublication,
                    offre.SalaireMin,
                    offre.SalaireMax,
                    DetecteurModeTravail.Detecter(offre.Titre, offre.Lieu, offre.Extrait),
                    source));
            }
        }

        return new RecherchePostesDto(
            postes
                .OrderByDescending(p => p.DatePublication ?? DateOnly.MinValue)
                .ThenBy(p => p.Titre, StringComparer.CurrentCultureIgnoreCase)
                .ToList(),
            recherches.Select(r => r.MotsCles).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            parSource.Select(s => s.Erreur).OfType<string>().ToList());
    }

    /// <summary>Recherches à lancer sur chaque source.</summary>
    public static IReadOnlyList<RecherchePoste> Planifier(RechercherPostesQuery request)
    {
        var choisie = ProvincesCanada.Trouver(request.Province);
        IReadOnlyList<ProvinceCanada> provinces = choisie is null ? ProvincesCanada.Toutes : [choisie];
        var recherches = new List<RecherchePoste>();
        foreach (var province in provinces)
        {
            var intitules = Intitules(request, province.Langue, choisie is null);
            recherches.AddRange(intitules.Select(i => new RecherchePoste(province, province.Lieux[0], i)));

            // Lieux complémentaires : le premier intitulé suffit, les autres appels seraient surtout des doublons.
            recherches.AddRange(province.Lieux.Skip(1).Select(l => new RecherchePoste(province, l, intitules[0])));
        }

        return recherches;
    }

    private static List<string> Intitules(RechercherPostesQuery request, LangueProvince langue, bool toutLePays)
    {
        var libres = request.MotsCles?.Trim() ?? string.Empty;
        var cnp = CodesCnp.Trouver(request.CodeCnp);
        if (cnp is null)
        {
            return [libres];
        }

        // L'intitulé anglais principal est gardé partout : même au Québec, une partie des offres est en anglais.
        IEnumerable<string> metiers = langue switch
        {
            LangueProvince.Anglais => cnp.MotsClesAnglais.Take(toutLePays ? 1 : IntitulesMax),
            _ => cnp.MotsCles.Take(toutLePays ? 1 : IntitulesMax - 1).Append(cnp.MotsClesAnglais[0]),
        };

        return metiers
            .Select(m => libres.Length > 0 ? $"{m} {libres}" : m)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private async Task<ReponseSource> InterrogerAsync(
        IFournisseurOffres fournisseur,
        IReadOnlyList<RecherchePoste> recherches,
        int nombre,
        CancellationToken cancellationToken)
    {
        var trouvailles = new List<(string, ProvinceCanada, OffreExterne)>();
        foreach (var recherche in recherches)
        {
            try
            {
                var offres = await fournisseur.RechercherAsync(
                    new CritereRecherche(recherche.MotsCles, recherche.Lieu, JoursMax, nombre, PaysRecherche.ParDefaut),
                    cancellationToken);
                trouvailles.AddRange(offres.Select(o => (fournisseur.Nom, recherche.Province, o)));
            }
            catch (FournisseurOffresIndisponibleException ex)
            {
                logger.LogWarning(ex, "Recherche de postes : {Source} indisponible ({Lieu}).", fournisseur.Nom, recherche.Lieu);
                return new ReponseSource(trouvailles, $"{fournisseur.Nom} : {ex.Message}");
            }
        }

        return new ReponseSource(trouvailles, null);
    }

    /// <summary>Offres d'une source, et son message d'erreur si elle a lâché en route.</summary>
    private sealed record ReponseSource(
        List<(string Source, ProvinceCanada Province, OffreExterne Offre)> Trouvailles,
        string? Erreur);
}

/// <summary>Un appel à une source : un intitulé dans un lieu d'une province.</summary>
public sealed record RecherchePoste(ProvinceCanada Province, string Lieu, string MotsCles);
