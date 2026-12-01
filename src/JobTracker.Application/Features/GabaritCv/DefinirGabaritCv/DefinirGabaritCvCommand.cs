using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.GabaritCv.DefinirGabaritCv;

/// <summary>
/// Commande qui enregistre le gabarit Word du CV ; un gabarit existant est remplacé.
/// </summary>
/// <param name="NomFichier">Nom du fichier téléversé (doit finir par « .docx »).</param>
/// <param name="Contenu">Contenu du fichier.</param>
public sealed record DefinirGabaritCvCommand(string NomFichier, byte[] Contenu) : IRequest<GabaritCvDto>;
