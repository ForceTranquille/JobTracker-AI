using JobTracker.Application.Dtos;
using JobTracker.Domain.Enums;
using MediatR;

namespace JobTracker.Application.Features.FonctionPublique.ChangerStatutOffrePublique;

/// <summary>Commande qui note la candidature, écarte l'offre ou la remet à l'étude.</summary>
/// <param name="Id">Offre concernée.</param>
/// <param name="Statut">Nouveau statut.</param>
/// <param name="DateCandidature">Date du dépôt (aujourd'hui si absente) quand le statut est « candidature envoyée ».</param>
public sealed record ChangerStatutOffrePubliqueCommand(
    Guid Id,
    StatutOffrePublique Statut,
    DateOnly? DateCandidature) : IRequest<OffreFonctionPubliqueDto>;
