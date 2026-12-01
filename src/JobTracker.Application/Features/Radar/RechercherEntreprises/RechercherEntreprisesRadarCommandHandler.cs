using JobTracker.Application.Abstractions.Offres;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Referentiels;
using MediatR;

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
/// Une source en échec est signalée dans <see cref="RechercheRadarDto.Erreurs"/> sans arrêter les autres. Les
/// employeurs anonymes (« Confidentiel »…) sont écartés. Pour chaque favori retrouvé, le nombre d'offres est
/// enregistré, ce qui alimente la tendance affichée sur sa fiche.
/// </para>
/// </remarks>
public sealed class RechercherEntreprisesRadarCommandHandler(
    IEnumerable<IFournisseurOffres> fournisseurs,
    IEntrepriseRadarRepository favorisRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<RechercherEntreprisesRadarCommand, RechercheRadarDto>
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

    /// <summary>Noms normalisés d'employeurs anonymes, sans intérêt pour le radar.</summary>
    private static readonly HashSet<string> _anonymes = new(StringComparer.Ordinal)
    {
        "confidentiel", "confidentielle", "confidential", "anonyme", "anonymous", "undisclosed",
        "entreprise confidentielle", "employeur confidentiel", "client confidentiel",
    };

    /// <inheritdoc />
    public async Task<RechercheRadarDto> Handle(RechercherEntreprisesRadarCommand request, CancellationToken cancellationToken)
    {
        var motsCles = Intitules(request.CodeCnp, request.Secteur);
        var pays = PaysRecherche.Normaliser(request.Pays);
        var lieu = request.Lieu?.Trim() ?? string.Empty;
        var erreurs = new List<string>();

        // Offres dédoublonnées par source et identifiant externe (un même poste revient pour plusieurs intitulés).
        var offres = new Dictionary<(string Source, string Id), (string Source, OffreExterne Offre)>();
        foreach (var fournisseur in fournisseurs.Where(f => f.PrendEnCharge(pays)))
        {
            foreach (var motCle in motsCles)
            {
                try
                {
                    var trouvees = await fournisseur.RechercherAsync(
                        new CritereRecherche(motCle, lieu, JoursMax, OffresParRecherche, pays),
                        cancellationToken);
                    foreach (var offre in trouvees)
                    {
                        offres.TryAdd((fournisseur.Nom, offre.IdExterne), (fournisseur.Nom, offre));
                    }
                }
                catch (FournisseurOffresIndisponibleException ex)
                {
                    erreurs.Add($"{fournisseur.Nom} (« {motCle} ») : {ex.Message}");
                }
            }
        }

        var groupes = offres.Values
            .Select(o => (o.Source, o.Offre, Cle: EntrepriseSuivie.Normaliser(o.Offre.NomEntreprise)))
            .Where(o => o.Cle.Length > 0 && !_anonymes.Contains(o.Cle))
            .GroupBy(o => o.Cle)
            .ToList();

        var favoris = await favorisRepository.ListerAsync(cancellationToken);
        var maintenant = timeProvider.GetUtcNow().UtcDateTime;
        var favorisMisAJour = false;

        var resultats = new List<ResultatRadarDto>(groupes.Count);
        foreach (var groupe in groupes)
        {
            var liste = groupe
                .OrderByDescending(o => o.Offre.DatePublication ?? DateOnly.MinValue)
                .ToList();
            var nom = groupe
                .GroupBy(o => o.Offre.NomEntreprise.Trim())
                .OrderByDescending(g => g.Count())
                .First().Key;

            var favori = favoris.FirstOrDefault(f => f.Correspond(nom));
            if (favori is not null)
            {
                favori.EnregistrerOffresActives(liste.Count, maintenant);
                favorisMisAJour = true;
            }

            resultats.Add(new ResultatRadarDto(
                nom,
                liste.Count,
                Distincts(liste.Select(o => o.Offre.Titre)),
                Distincts(liste.Select(o => o.Offre.Lieu)),
                Distincts(liste.Select(o => o.Source), int.MaxValue),
                liste[0].Offre.DatePublication,
                liste[0].Offre.Url,
                favori?.Id,
                favori?.Statut,
                favori?.Tendance));
        }

        if (favorisMisAJour)
        {
            await unitOfWork.SauvegarderAsync(cancellationToken);
        }

        var tries = resultats
            .OrderByDescending(r => r.NombreOffres)
            .ThenBy(r => r.Nom, StringComparer.CurrentCultureIgnoreCase)
            .Take(MaxEntreprises)
            .ToList();
        return new RechercheRadarDto(tries, motsCles, offres.Count, erreurs);
    }

    /// <summary>
    /// Intitulés à chercher : ceux du code CNP (suivis du secteur s'il est saisi), sinon le secteur seul, sinon
    /// <see cref="MotsClesParDefaut"/>.
    /// </summary>
    public static IReadOnlyList<string> Intitules(string? codeCnp, string? secteur)
    {
        var cnp = CodesCnp.Trouver(codeCnp);
        var complement = secteur?.Trim() ?? string.Empty;

        IEnumerable<string> intitules = cnp is not null
            ? cnp.MotsCles.Select(m => complement.Length > 0 ? $"{m} {complement}" : m)
            : complement.Length > 0
                ? new[] { complement }
                : MotsClesParDefaut;

        return intitules.Distinct(StringComparer.OrdinalIgnoreCase).Take(MaxRecherches).ToList();
    }

    private static List<string> Distincts(IEnumerable<string?> valeurs, int maximum = 3) =>
        valeurs
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(v => v!.Trim())
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .Take(maximum)
            .ToList();
}
