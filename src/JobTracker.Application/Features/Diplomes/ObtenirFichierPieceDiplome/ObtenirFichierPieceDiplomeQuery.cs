using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Diplomes.ObtenirFichierPieceDiplome;

/// <summary>Requête qui retourne le fichier d'une pièce, ou <c>null</c> si elle n'existe pas pour ce diplôme.</summary>
/// <param name="DiplomeId">Diplôme concerné.</param>
/// <param name="PieceId">Pièce demandée.</param>
public sealed record ObtenirFichierPieceDiplomeQuery(Guid DiplomeId, Guid PieceId) : IRequest<FichierPieceDiplomeDto?>;
