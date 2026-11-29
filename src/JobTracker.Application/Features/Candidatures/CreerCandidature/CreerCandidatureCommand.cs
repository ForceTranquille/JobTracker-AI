using MediatR;

namespace JobTracker.Application.Features.Candidatures.CreerCandidature;

/// <summary>
/// Commande de création d'une candidature (au statut brouillon) pour une offre existante.
/// Retourne l'identifiant de la candidature créée.
/// </summary>
/// <param name="OffreEmploiId">Offre d'emploi visée.</param>
/// <param name="Notes">Notes personnelles facultatives.</param>
public sealed record CreerCandidatureCommand(Guid OffreEmploiId, string? Notes = null) : IRequest<Guid>;
