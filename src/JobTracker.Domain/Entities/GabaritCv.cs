using System.IO.Compression;
using JobTracker.Domain.Common;

namespace JobTracker.Domain.Entities;

/// <summary>
/// Gabarit Word (.docx) de l'utilisateur pour l'export du CV adapté. Le frontend remplit ses balises
/// (<c>{nom}</c>, <c>{titre}</c>, sections…) avec le CV rédigé pour chaque offre. Il y a au plus un gabarit.
/// </summary>
/// <remarks>
/// Le fichier vient de l'utilisateur et sera rouvert par le navigateur : on vérifie qu'il s'agit bien d'un
/// document Word (archive ZIP avec <c>word/document.xml</c>), sans macro, et que sa taille décompressée reste
/// raisonnable (protection contre une « bombe ZIP »).
/// </remarks>
public sealed class GabaritCv : BaseEntity
{
    /// <summary>Taille maximale du fichier : 5 Mo (un CV avec quelques images tient largement).</summary>
    public const int TailleMaxOctets = 5 * 1024 * 1024;

    /// <summary>Taille décompressée maximale de l'archive : 50 Mo.</summary>
    public const long TailleDecompresseeMaxOctets = 50L * 1024 * 1024;

    /// <summary>Nombre maximal de fichiers dans l'archive.</summary>
    public const int NombreMaxEntrees = 1_000;

    /// <summary>Longueur maximale du nom de fichier.</summary>
    public const int LongueurMaxNomFichier = 200;

    /// <summary>Partie obligatoire d'un document Word.</summary>
    private const string PartieDocument = "word/document.xml";

    /// <summary>Constructeur réservé à EF Core.</summary>
    private GabaritCv()
    {
    }

    /// <summary>Nom du fichier d'origine (ex. « Mon CV.docx »).</summary>
    public string NomFichier { get; private set; } = null!;

    /// <summary>Contenu du fichier .docx.</summary>
    public byte[] Contenu { get; private set; } = [];

    /// <summary>Taille du fichier en octets.</summary>
    public int TailleOctets { get; private set; }

    /// <summary>Crée un gabarit validé.</summary>
    /// <exception cref="DomainException">Si le nom ou le contenu n'est pas celui d'un document Word valide.</exception>
    public static GabaritCv Creer(string nomFichier, byte[] contenu)
    {
        var gabarit = new GabaritCv();
        gabarit.Appliquer(nomFichier, contenu);
        return gabarit;
    }

    /// <summary>Remplace le fichier par un autre (mêmes règles qu'à la création).</summary>
    /// <exception cref="DomainException">Si le nouveau fichier n'est pas valide ; le gabarit reste alors inchangé.</exception>
    public void Remplacer(string nomFichier, byte[] contenu)
    {
        Appliquer(nomFichier, contenu);
        MarquerModifie();
    }

    private void Appliquer(string nomFichier, byte[] contenu)
    {
        var nom = Guard.AgainstNullOrWhiteSpace(NettoyerNom(nomFichier), nameof(NomFichier), LongueurMaxNomFichier);
        if (!nom.EndsWith(".docx", StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException("Le gabarit doit être un document Word (.docx).");
        }

        ArgumentNullException.ThrowIfNull(contenu);
        if (contenu.Length == 0)
        {
            throw new DomainException("Le fichier du gabarit est vide.");
        }

        if (contenu.Length > TailleMaxOctets)
        {
            throw new DomainException($"Le gabarit ne doit pas dépasser {TailleMaxOctets / (1024 * 1024)} Mo.");
        }

        VerifierDocumentWord(contenu);

        NomFichier = nom;
        Contenu = contenu.ToArray();
        TailleOctets = contenu.Length;
    }

    /// <summary>
    /// Garde le seul nom du fichier : sans dossier (séparateurs Windows ou Unix, quel que soit le serveur) ni
    /// caractère de contrôle.
    /// </summary>
    private static string NettoyerNom(string? nomFichier)
    {
        if (string.IsNullOrWhiteSpace(nomFichier))
        {
            return string.Empty;
        }

        var nom = nomFichier.Replace('\\', '/');
        nom = nom[(nom.LastIndexOf('/') + 1)..];
        return new string(nom.Where(c => !char.IsControl(c)).ToArray()).Trim();
    }

    /// <summary>
    /// Vérifie que le contenu est un .docx lisible, sans macro et de taille décompressée raisonnable. Les tailles
    /// annoncées par l'archive pouvant être falsifiées, chaque fichier interne est réellement décompressé, en
    /// s'arrêtant dès que la limite est dépassée.
    /// </summary>
    private static void VerifierDocumentWord(byte[] contenu)
    {
        try
        {
            using var flux = new MemoryStream(contenu, writable: false);
            using var archive = new ZipArchive(flux, ZipArchiveMode.Read);

            if (archive.Entries.Count > NombreMaxEntrees)
            {
                throw new DomainException("Le gabarit contient trop de fichiers internes pour un document Word.");
            }

            long total = 0;
            var aDocument = false;
            var tampon = new byte[81_920];
            foreach (var entree in archive.Entries)
            {
                using (var lecture = entree.Open())
                {
                    int lus;
                    while ((lus = lecture.Read(tampon, 0, tampon.Length)) > 0)
                    {
                        total += lus;
                        if (total > TailleDecompresseeMaxOctets)
                        {
                            throw new DomainException("Le gabarit est trop volumineux une fois décompressé.");
                        }
                    }
                }

                if (entree.FullName.Equals(PartieDocument, StringComparison.OrdinalIgnoreCase))
                {
                    aDocument = true;
                }

                if (entree.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase))
                {
                    throw new DomainException("Le gabarit contient des macros : enregistrez-le en .docx sans macro.");
                }
            }

            if (!aDocument)
            {
                throw new DomainException("Le fichier n'est pas un document Word valide.");
            }
        }
        catch (InvalidDataException)
        {
            throw new DomainException("Le fichier n'est pas un document Word valide.");
        }
    }
}
