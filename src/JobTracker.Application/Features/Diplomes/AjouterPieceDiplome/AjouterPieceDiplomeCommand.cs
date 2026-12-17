using JobTracker.Application.Dtos;
using JobTracker.Domain.Enums;
using MediatR;

namespace JobTracker.Application.Features.Diplomes.AjouterPieceDiplome;

/// <summary>Commande qui joint un fichier (PDF ou photo) à un diplôme.</summary>
/// <param name="DiplomeId">Diplôme concerné.</param>
/// <param name="Type">Nature de la pièce.</param>
/// <param name="NomFichier">Nom du fichier téléversé.</param>
/// <param name="Contenu">Contenu du fichier.</param>
public sealed record AjouterPieceDiplomeCommand(
    Guid DiplomeId,
    TypePieceDiplome Type,
    string NomFichier,
    byte[] Contenu) : IRequest<PieceDiplomeDto>;
