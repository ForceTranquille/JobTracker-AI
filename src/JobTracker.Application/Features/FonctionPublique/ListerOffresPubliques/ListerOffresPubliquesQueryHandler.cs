using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Enums;
using JobTracker.Domain.Referentiels;
using MediatR;

namespace JobTracker.Application.Features.FonctionPublique.ListerOffresPubliques;

/// <summary>
/// Retourne les offres : d'abord celles à l'étude et encore ouvertes, de la plus prioritaire à la moins
/// prioritaire (à priorité égale, la date limite la plus proche), puis les autres, les plus récentes d'abord.
/// </summary>
public sealed class ListerOffresPubliquesQueryHandler(
    IOffreFonctionPubliqueRepository repository,
    EvaluationOffres evaluation) : IRequestHandler<ListerOffresPubliquesQuery, FonctionPubliqueDto>
{
    /// <inheritdoc />
    public async Task<FonctionPubliqueDto> Handle(ListerOffresPubliquesQuery request, CancellationToken cancellationToken)
    {
        var contexte = await evaluation.ChargerAsync(cancellationToken);
        var offres = (await repository.ListerAsync(cancellationToken))
            .Select(o => EvaluationOffres.Evaluer(o, contexte))
            .ToList();

        bool active(OffreFonctionPubliqueDto o) => o.Statut == StatutOffrePublique.AEtudier && !o.Expiree;

        var triees = offres
            .Where(active)
            .OrderByDescending(o => o.Priorite)
            .ThenBy(o => o.JoursRestants ?? int.MaxValue)
            .ThenBy(o => o.Titre, StringComparer.CurrentCultureIgnoreCase)
            .Concat(offres.Where(o => !active(o)).OrderByDescending(o => o.AjouteeLeUtc))
            .ToList();

        return new FonctionPubliqueDto(
            triees,
            contexte.NiveauReconnu,
            contexte.AnneesExperience,
            CorpsEmploiPublics.Tous.Select(CorpsEmploiDto.Depuis).ToList());
    }
}
