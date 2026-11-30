using MediatR;

namespace JobTracker.Application.Features.Candidatures.GenererCvAdapte;

/// <summary>
/// Commande qui fait rédiger par l'IA un CV adapté à l'offre d'une candidature, à partir du profil, puis
/// l'enregistre sur la candidature. Retourne le CV au format texte structuré (« # » nom, « ## » sections,
/// « - » puces), prêt à être exporté en Word ou en PDF par le frontend.
/// </summary>
/// <param name="CandidatureId">Candidature concernée.</param>
public sealed record GenererCvAdapteCommand(Guid CandidatureId) : IRequest<string>;
