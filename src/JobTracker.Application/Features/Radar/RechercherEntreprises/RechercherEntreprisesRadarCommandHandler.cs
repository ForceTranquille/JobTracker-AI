using JobTracker.Application.Abstractions.Offres;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Referentiels;
using MediatR;
using Microsoft.Extensions.Logging;

namespace JobTracker.Application.Features.Radar.RechercherEntreprises;

/// <summary>
/// Radar d'embauche : interroge les sources d'offres (Adzuna, Jooble ou les offres d'exemple) pour chaque intitulé
/// du métier visé, regroupe les offres par employeur et classe les entreprises par nombre d'offres actives.
/// </summary>
/// <remarks>
/// <para>
/// Intitulés cherchés : ceux du code CNP (complétés par le secteur s'il est saisi), sinon le secteur seul, sinon
/// des intitulés généraux des TI. Au plus <see cref="MaxRecherches"/> intitulés par source.
/// </para>
/// <para>
/// Une source en échec est signalée une seule fois dans <see cref="RechercheRadarDto.Erreurs"/> et n'est plus
/// interrogée pour les intitulés suivants (quota atteint, clé refusée…), sans arrêter les autres sources. Une même
/// annonce publiée sur deux sources (même lien) n'est comptée qu'une fois. Les employeurs anonymes
/// (« Confidentiel »…) sont écartés.
/// </para>
/// <para>
/// Favoris : chaque groupe d'offres est rattaché au plus à un favori (nom identique en priorité, sinon nom
/// contenu : « Desjardins » couvre « Mouvement Desjardins »). Le nombre d'offres d'un favori est la somme de ses
/// groupes, enregistré une seule fois par recherche avec la clé des critères : la tendance ne compare que des
/// recherches faites avec les mêmes critères.
/// </para>
/// </remarks>
public sealed class RechercherEntreprisesRadarCommandHandler(
    IEnumerable<IFournisseurOffres> fournisseurs,
    IEntrepriseRadarRepository favorisRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<RechercherEntreprisesRadarCommandHandler> logger) : IRequestHandler<RechercherEntreprisesRadarCommand, RechercheRadarDto>
{
    /// <summary>Nombre maximal d'intitulés cherchés par source.</summary>
    public const int MaxRecherches = 4;

    /// <summary>Ancienneté maximale des offres prises en compte (jours).</summary>
    public const int JoursMax = 30;

    /// <summary>Offres demandées par recherche.</summary>
    public const int OffresParRecherche = 50;

    /// <summary>Nombre maximal d'entreprises renvoyées.</summary>
    public const int MaxEntreprises = 100;

    /// <summary>Intitulés cherchés quand ni métier ni secteur n'est donné.</summary>
    public static readonly IReadOnlyList<string> MotsClesParDefaut = ["développeur", "analyste informatique"];

    /// <summary>Intitulés généraux pour les pays qui recrutent en anglais.</summary>
    public static readonly IReadOnlyList<string> MotsClesParDefautAnglais = ["software developer", "IT analyst"];

    /// <summary>Noms normalisés d'employeurs anonymes, sans intérêt pour le radar.</summary>
    private static readonly HashSet<string> _anonymes = new(StringComparer.Ordinal)
    {
        "confidentiel", "confidentielle", "confidential", "anonyme", "anonymous", "undisclosed",
        "entreprise confidentielle", "employeur confidentiel", "client confidentiel",
    };

    /// <inheritdoc />
    public async Task<RechercheRadarDto> Handle(RechercherEntreprisesRadarCommand request, CancellationToken cancellationToken)
    {
        var pays = PaysRecherche.Normaliser(request.Pays);
        var motsCles = Intitules(request.CodeCnp, request.Secteur, pays);
        var lieu = request.Lieu?.Trim() ?? string.Empty;
        var criteres = CleCriteres(pays, lieu, request.CodeCnp, request.Secteur);
        var erreurs = new List<string>();

        // Offres dédoublonnées par source et identifiant (un même poste revient pour plusieurs intitulés), puis par
        // lien (la même annonce sur deux sources).
        var offres = new Dictionary<(string Source, string Id), (string Source, OffreExterne Offre)>();
        var liens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sources = fournisseurs.Where(f => f.PrendEnCharge(pays)).ToList();
        if (sources.Count == 0)
        {
            // Rien à interroger : la page l'explique au lieu d'afficher une recherche vide. La piste de configuration
            // reste dans le journal (Adzuna pour l'Amérique du Nord et l'Europe, Jooble pour le Maroc et le Golfe).
            logger.LogWarning(
                "Radar : aucune source d'offres ne couvre le pays « {Pays} » (clés Adzuna ou Jooble à configurer).", pays);
            return new RechercheRadarDto([], motsCles, 0, [], criteres, AucuneSource: true);
        }

        foreach (var fournisseur in sources)
        {
            foreach (var motCle in motsCles)
            {
                IReadOnlyList<OffreExterne> trouvees;
                try
                {
                    trouvees = await fournisseur.RechercherAsync(
                        new CritereRecherche(motCle, lieu, JoursMax, OffresParRecherche, pays),
                        cancellationToken);
                }
                catch (FournisseurOffresIndisponibleException ex)
                {
                    logger.LogWarning(ex, "Radar : la source {Source} est indisponible ({MotCle}).", fournisseur.Nom, motCle);
                    erreurs.Add($"{fournisseur.Nom} : {ex.Message}");
                    break;
                }

                foreach (var offre in trouvees)
                {
                    if (!offres.ContainsKey((fournisseur.Nom, offre.IdExterne))
                        && (string.IsNullOrWhiteSpace(offre.Url) || liens.Add(offre.Url.Trim())))
                    {
                        offres[(fournisseur.Nom, offre.IdExterne)] = (fournisseur.Nom, offre);
                    }
                }
            }
        }

        var groupes = offres.Values
            .Select(o => (o.Source, o.Offre, Cle: EntrepriseSuivie.Normaliser(o.Offre.NomEntreprise)))
            .Where(o => o.Cle.Length > 0 && !_anonymes.Contains(o.Cle))
            .GroupBy(o => o.Cle)
            .Select(g => new Groupe(
                g.Key,
                g.GroupBy(o => o.Offre.NomEntreprise.Trim()).OrderByDescending(n => n.Count()).First().Key,
                g.OrderByDescending(o => o.Offre.DatePublication ?? DateOnly.MinValue).ToList()))
            .ToList();

        // Un groupe → au plus un favori : nom normalisé identique en priorité, sinon nom contenu.
        var favoris = await favorisRepository.ListerAsync(cancellationToken);
        var favoriDuGroupe = new Dictionary<string, EntrepriseRadar>(StringComparer.Ordinal);
        foreach (var groupe in groupes)
        {
            var favori = favoris.FirstOrDefault(f => EntrepriseSuivie.Normaliser(f.Nom) == groupe.Cle)
                ?? favoris.FirstOrDefault(f => f.Correspond(groupe.Nom));
            if (favori is not null)
            {
                favoriDuGroupe[groupe.Cle] = favori;
            }
        }

        // Une seule observation par favori : la somme de ses groupes.
        var maintenant = timeProvider.GetUtcNow().UtcDateTime;
        var observations = groupes
            .Where(g => favoriDuGroupe.ContainsKey(g.Cle))
            .GroupBy(g => favoriDuGroupe[g.Cle])
            .ToList();
        foreach (var observation in observations)
        {
            observation.Key.EnregistrerOffresActives(observation.Sum(g => g.Offres.Count), criteres, maintenant);
        }

        if (observations.Count > 0)
        {
            await unitOfWork.SauvegarderAsync(cancellationToken);
        }

        var resultats = groupes
            .Select(g =>
            {
                var favori = favoriDuGroupe.GetValueOrDefault(g.Cle);
                return new ResultatRadarDto(
                    g.Nom,
                    g.Offres.Count,
                    Distincts(g.Offres.Select(o => o.Offre.Titre)),
                    Distincts(g.Offres.Select(o => o.Offre.Lieu)),
                    Distincts(g.Offres.Select(o => o.Source), int.MaxValue),
                    g.Offres[0].Offre.DatePublication,
                    g.Offres[0].Offre.Url,
                    favori?.Id,
                    favori?.Statut,
                    favori?.Tendance);
            })
            .OrderByDescending(r => r.NombreOffres)
            .ThenBy(r => r.Nom, StringComparer.CurrentCultureIgnoreCase)
            .Take(MaxEntreprises)
            .ToList();
        return new RechercheRadarDto(resultats, motsCles, offres.Count, erreurs, criteres);
    }

    /// <summary>
    /// Clé des critères d'une recherche (pays, lieu, métier, secteur), en minuscules : deux recherches de même clé
    /// sont comparables pour la tendance.
    /// </summary>
    public static string CleCriteres(string pays, string? lieu, string? codeCnp, string? secteur) =>
        string.Join('|', pays, lieu?.Trim() ?? string.Empty, codeCnp?.Trim() ?? string.Empty, secteur?.Trim() ?? string.Empty)
            .ToLowerInvariant();

    /// <summary>
    /// Intitulés cherchés : ceux du métier (code CNP) dans la langue des offres du pays, complétés par le secteur ;
    /// le secteur seul s'il n'y a pas de métier ; sinon des intitulés généraux. Au Canada, deux intitulés français
    /// et un anglais ; dans les pays francophones, deux français et un anglais ; ailleurs, trois intitulés anglais.
    /// </summary>
    public static IReadOnlyList<string> Intitules(string? codeCnp, string? secteur, string? pays = null)
    {
        var cnp = CodesCnp.Trouver(codeCnp);
        var complement = secteur?.Trim() ?? string.Empty;
        var anglais = PaysRecherche.LangueOffres(pays) == "en";

        IEnumerable<string> metier = cnp is null
            ? []
            : anglais
                ? cnp.MotsClesAnglais
                : cnp.MotsCles.Where(m => !cnp.MotsClesAnglais.Contains(m, StringComparer.OrdinalIgnoreCase)).Take(2)
                    .Concat(cnp.MotsClesAnglais.Take(1));

        IEnumerable<string> intitules = cnp is not null
            ? metier.Select(m => complement.Length > 0 ? $"{m} {complement}" : m)
            : complement.Length > 0
                ? new[] { complement }
                : anglais ? MotsClesParDefautAnglais : MotsClesParDefaut;

        return intitules.Distinct(StringComparer.OrdinalIgnoreCase).Take(MaxRecherches).ToList();
    }

    private static List<string> Distincts(IEnumerable<string?> valeurs, int maximum = 3) =>
        valeurs
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => v!.Trim())
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .Take(maximum)
            .ToList();

    /// <summary>Offres d'un même employeur.</summary>
    private sealed record Groupe(string Cle, string Nom, List<(string Source, OffreExterne Offre, string Cle)> Offres);
}
