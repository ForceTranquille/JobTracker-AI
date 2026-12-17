using MediatR;

namespace JobTracker.Application.Features.Diplomes.SupprimerPieceDiplome;

/// <summary>Commande qui retire une pièce d'un diplôme.</summary>
/// <param name="DiplomeId">Diplôme concerné.</param>
/// <param name="PieceId">Pièce à retirer.</param>
public sealed record SupprimerPieceDiplomeCommand(Guid DiplomeId, Guid PieceId) : IRequest;
