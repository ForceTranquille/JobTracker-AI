using JobTracker.Domain.Enums;
using MediatR;

namespace JobTracker.Application.Features.Candidatures.ChangerStatutCandidature;

/// <summary>
/// Commande qui fait évoluer le statut d'une candidature selon les transitions autorisées par le domaine.
/// </summary>
/// <param name="CandidatureId">Candidature concernée.</param>
/// <param name="NouveauStatut">Statut visé.</param>
/// <param name="Commentaire">Commentaire facultatif conservé dans l'historique.</param>
public sealed record ChangerStatutCandidatureCommand(
    Guid CandidatureId,
    StatutCandidature NouveauStatut,
    string? Commentaire = null) : IRequest;
