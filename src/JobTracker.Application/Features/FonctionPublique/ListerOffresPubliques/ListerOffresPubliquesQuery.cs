using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.FonctionPublique.ListerOffresPubliques;

/// <summary>Requête qui retourne les offres de la fonction publique, évaluées pour aujourd'hui.</summary>
public sealed record ListerOffresPubliquesQuery : IRequest<FonctionPubliqueDto>;
