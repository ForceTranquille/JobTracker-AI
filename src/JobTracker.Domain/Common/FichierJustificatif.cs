namespace JobTracker.Domain.Common;

/// <summary>
/// Vérifie un document téléversé comme justificatif (diplôme, relevé, équivalence) : un PDF ou une photo, de taille
/// raisonnable. Le type est reconnu par la signature des premiers octets ; le nom et le type déclaré par le
/// navigateur ne sont pas fiables.
/// </summary>
public static class FichierJustificatif
{
    /// <summary>Taille maximale d'un fichier : 10 Mo (une photo d'iPhone ou un PDF numérisé y tient).</summary>
    public const int TailleMaxOctets = 10 * 1024 * 1024;

    /// <summary>Longueur maximale du nom de fichier.</summary>
    public const int LongueurMaxNomFichier = 200;

    /// <summary>Type MIME d'un PDF.</summary>
    public const string Pdf = "application/pdf";

    /// <summary>Type MIME d'une photo JPEG.</summary>
    public const string Jpeg = "image/jpeg";

    /// <summary>Type MIME d'une image PNG.</summary>
    public const string Png = "image/png";

    /// <summary>Type MIME d'une image WebP.</summary>
    public const string Webp = "image/webp";

    /// <summary>Message commun aux formats refusés.</summary>
    public const string MessageFormat =
        "Ce format n'est pas pris en charge : envoyez un PDF ou une photo (JPEG, PNG ou WebP).";

    /// <summary>
    /// Vérifie le fichier et retourne son nom nettoyé et son type MIME réel.
    /// </summary>
    /// <exception cref="DomainException">Si le nom est vide, le fichier vide ou trop gros, ou le format non pris en charge.</exception>
    public static (string NomFichier, string TypeContenu) Verifier(string? nomFichier, byte[]? contenu)
    {
        var nom = Guard.AgainstNullOrWhiteSpace(NettoyerNom(nomFichier), "NomFichier", LongueurMaxNomFichier);

        if (contenu is null || contenu.Length == 0)
        {
            throw new DomainException("Le fichier est vide.");
        }

        if (contenu.Length > TailleMaxOctets)
        {
            throw new DomainException($"Le fichier ne doit pas dépasser {TailleMaxOctets / (1024 * 1024)} Mo.");
        }

        var type = DetecterType(contenu) ?? throw new DomainException(MessageFormat);
        return (nom, type);
    }

    /// <summary>Type MIME reconnu d'après la signature du contenu, ou <c>null</c> si le format n'est pas accepté.</summary>
    public static string? DetecterType(ReadOnlySpan<byte> contenu)
    {
        if (contenu.StartsWith("%PDF-"u8))
        {
            return Pdf;
        }

        if (contenu.Length >= 3 && contenu[0] == 0xFF && contenu[1] == 0xD8 && contenu[2] == 0xFF)
        {
            return Jpeg;
        }

        if (contenu.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return Png;
        }

        if (contenu.Length >= 12 && contenu[..4].SequenceEqual("RIFF"u8) && contenu[8..12].SequenceEqual("WEBP"u8))
        {
            return Webp;
        }

        return null;
    }

    /// <summary>
    /// Garde le seul nom du fichier : sans dossier (séparateurs Windows ou Unix) ni caractère de contrôle.
    /// </summary>
    public static string NettoyerNom(string? nomFichier)
    {
        if (string.IsNullOrWhiteSpace(nomFichier))
        {
            return string.Empty;
        }

        var nom = nomFichier.Replace('\\', '/');
        nom = nom[(nom.LastIndexOf('/') + 1)..];
        return new string(nom.Where(c => !char.IsControl(c)).ToArray()).Trim();
    }
}
