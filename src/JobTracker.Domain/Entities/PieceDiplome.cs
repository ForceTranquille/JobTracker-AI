using JobTracker.Domain.Common;
using JobTracker.Domain.Enums;

namespace JobTracker.Domain.Entities;

/// <summary>
/// Fichier joint à un diplôme : copie du diplôme, évaluation comparative, relevé de notes… Le type réel du fichier
/// est lu dans son contenu (PDF, JPEG, PNG ou WebP), jamais déduit du nom ou de ce que déclare le navigateur.
/// </summary>
public sealed class PieceDiplome : BaseEntity
{
    /// <summary>Nombre maximal de pièces pour un même diplôme.</summary>
    public const int NombreMaxParDiplome = 10;

    /// <summary>Constructeur réservé à EF Core.</summary>
    private PieceDiplome()
    {
    }

    /// <summary>Diplôme auquel la pièce est jointe.</summary>
    public Guid DiplomeId { get; private set; }

    /// <summary>Nature de la pièce.</summary>
    public TypePieceDiplome Type { get; private set; }

    /// <summary>Nom du fichier d'origine, sans dossier.</summary>
    public string NomFichier { get; private set; } = null!;

    /// <summary>Type MIME lu dans le contenu (ex. <c>application/pdf</c>).</summary>
    public string TypeContenu { get; private set; } = null!;

    /// <summary>Contenu du fichier.</summary>
    public byte[] Contenu { get; private set; } = [];

    /// <summary>Taille du fichier en octets.</summary>
    public int TailleOctets { get; private set; }

    /// <summary>Crée une pièce validée.</summary>
    /// <exception cref="DomainException">Si le diplôme, le type, le nom ou le contenu n'est pas valide.</exception>
    public static PieceDiplome Creer(Guid diplomeId, TypePieceDiplome type, string nomFichier, byte[] contenu)
    {
        if (!Enum.IsDefined(type))
        {
            throw new DomainException("Le type de la pièce n'est pas reconnu.");
        }

        var fichier = FichierJustificatif.Verifier(nomFichier, contenu);

        return new PieceDiplome
        {
            DiplomeId = Guard.AgainstEmpty(diplomeId, nameof(DiplomeId)),
            Type = type,
            NomFichier = fichier.NomFichier,
            TypeContenu = fichier.TypeContenu,
            Contenu = contenu.ToArray(),
            TailleOctets = contenu.Length,
        };
    }

    /// <summary>Change la nature de la pièce (un relevé classé par erreur comme diplôme, par exemple).</summary>
    /// <exception cref="DomainException">Si le type n'est pas reconnu.</exception>
    public void Reclasser(TypePieceDiplome type)
    {
        if (!Enum.IsDefined(type))
        {
            throw new DomainException("Le type de la pièce n'est pas reconnu.");
        }

        Type = type;
        MarquerModifie();
    }
}
