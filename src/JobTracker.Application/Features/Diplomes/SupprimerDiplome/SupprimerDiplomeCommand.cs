using MediatR;

namespace JobTracker.Application.Features.Diplomes.SupprimerDiplome;

/// <summary>Commande qui supprime un diplôme et toutes ses pièces.</summary>
/// <param name="Id">Diplôme à supprimer.</param>
public sealed record SupprimerDiplomeCommand(Guid Id) : IRequest;
