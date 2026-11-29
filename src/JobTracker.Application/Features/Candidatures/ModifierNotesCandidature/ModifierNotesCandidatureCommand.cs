using MediatR;

namespace JobTracker.Application.Features.Candidatures.ModifierNotesCandidature;

/// <summary>
/// Commande qui remplace les notes personnelles d'une candidature ; une valeur vide les efface.
/// </summary>
public sealed record ModifierNotesCandidatureCommand(Guid CandidatureId, string? Notes) : IRequest;
