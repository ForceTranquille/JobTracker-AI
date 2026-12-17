using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Diplomes.LireDocumentDiplome;

/// <summary>
/// Commande qui fait lire un document par l'IA pour préremplir la fiche d'un diplôme. Rien n'est enregistré.
/// </summary>
/// <param name="NomFichier">Nom du fichier téléversé.</param>
/// <param name="Contenu">Contenu du fichier (PDF ou photo).</param>
public sealed record LireDocumentDiplomeCommand(string NomFichier, byte[] Contenu) : IRequest<LectureDiplomeDto>;
