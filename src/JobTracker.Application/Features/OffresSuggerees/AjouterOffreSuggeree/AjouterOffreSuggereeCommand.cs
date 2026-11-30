using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.OffresSuggerees.AjouterOffreSuggeree;

/// <summary>
/// Commande qui transforme une offre suggérée en candidature : entreprise (trouvée par son nom ou créée),
/// offre d'emploi (compétences et salaire repris) et candidature au statut <c>Brouillon</c>, avec le score.
/// </summary>
/// <param name="Id">Offre suggérée à ajouter.</param>
public sealed record AjouterOffreSuggereeCommand(Guid Id) : IRequest<OffreSuggereeAjouteeDto>;
