using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.OffresEmploi.AnalyserOffreEmploi;

/// <summary>
/// Commande qui fait extraire par l'IA les compétences de la description d'une offre et ajoute à l'offre
/// celles qu'elle ne contient pas encore. Retourne l'offre mise à jour.
/// </summary>
/// <param name="OffreEmploiId">Offre à analyser.</param>
public sealed record AnalyserOffreEmploiCommand(Guid OffreEmploiId) : IRequest<OffreEmploiDto>;
