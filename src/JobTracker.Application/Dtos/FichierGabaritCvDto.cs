namespace JobTracker.Application.Dtos;

/// <summary>
/// Fichier du gabarit Word du CV, prêt à être renvoyé au navigateur.
/// </summary>
/// <param name="NomFichier">Nom du fichier d'origine.</param>
/// <param name="Contenu">Contenu du document .docx.</param>
public sealed record FichierGabaritCvDto(string NomFichier, byte[] Contenu);
