namespace JobTracker.Application.Dtos;

/// <summary>
/// Informations sur le gabarit Word du CV, sans son contenu.
/// </summary>
/// <param name="NomFichier">Nom du fichier d'origine.</param>
/// <param name="TailleOctets">Taille du fichier.</param>
/// <param name="ModifieLeUtc">Date du dernier téléversement (UTC).</param>
public sealed record GabaritCvDto(string NomFichier, int TailleOctets, DateTime ModifieLeUtc);
