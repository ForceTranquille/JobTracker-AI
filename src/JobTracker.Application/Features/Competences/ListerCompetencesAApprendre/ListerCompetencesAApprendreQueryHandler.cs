using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Services;
using MediatR;

namespace JobTracker.Application.Features.Competences.ListerCompetencesAApprendre;

/// <summary>
/// Agrège les compétences manquantes des offres visées par les candidatures non terminées.
/// </summary>
/// <remarks>
/// La correspondance est recalculée avec <see cref="CalculateurCorrespondance"/> : la liste reste juste même si
/// aucun score n'a été enregistré ou si le profil a changé depuis. Les noms sont regroupés par forme normalisée
/// (<see cref="NormaliseurCompetence"/>) ; chaque offre ne compte qu'une fois, même si plusieurs candidatures la visent.
/// Résultat trié par nombre d'offres décroissant, puis par nom ; au plus <see cref="NombreMaximum"/> éléments.
/// </remarks>
public sealed class ListerCompetencesAApprendreQueryHandler(
    ICandidatureRepository candidatureRepository,
    IOffreEmploiRepository offreEmploiRepository,
    IProfilRepository profilRepository)
    : IRequestHandler<ListerCompetencesAApprendreQuery, IReadOnlyList<CompetenceAApprendreDto>>
{
    /// <summary>Nombre maximal de compétences retournées.</summary>
    public const int NombreMaximum = 20;

    /// <inheritdoc />
    public async Task<IReadOnlyList<CompetenceAApprendreDto>> Handle(
        ListerCompetencesAApprendreQuery request,
        CancellationToken cancellationToken)
    {
        var profil = await profilRepository.ObtenirAsync(cancellationToken);
        if (profil is null)
        {
            return [];
        }

        var candidatures = await candidatureRepository.ListerAsync(null, cancellationToken);
        var offresVisees = candidatures
            .Where(c => !c.EstTerminee)
            .Select(c => c.OffreEmploiId)
            .ToHashSet();

        if (offresVisees.Count == 0)
        {
            return [];
        }

        // Une seule lecture des offres (plutôt qu'une requête par candidature).
        var offres = await offreEmploiRepository.ListerAsync(null, cancellationToken);

        // Forme normalisée → (nom affiché, nombre d'offres).
        var compteurs = new Dictionary<string, (string Nom, int NombreOffres)>(StringComparer.Ordinal);

        foreach (var offre in offres.Where(o => offresVisees.Contains(o.Id)))
        {
            var manquantes = CalculateurCorrespondance.Calculer(profil, offre).CompetencesManquantes;
            var vuesDansOffre = new HashSet<string>(StringComparer.Ordinal);

            foreach (var nom in manquantes)
            {
                var cle = NormaliseurCompetence.Normaliser(nom);
                if (cle.Length == 0 || !vuesDansOffre.Add(cle))
                {
                    continue;
                }

                compteurs[cle] = compteurs.TryGetValue(cle, out var existant)
                    ? (existant.Nom, existant.NombreOffres + 1)
                    : (nom, 1);
            }
        }

        return compteurs.Values
            .OrderByDescending(c => c.NombreOffres)
            .ThenBy(c => c.Nom, StringComparer.OrdinalIgnoreCase)
            .Take(NombreMaximum)
            .Select(c => new CompetenceAApprendreDto(c.Nom, c.NombreOffres))
            .ToList();
    }
}
