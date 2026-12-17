using System.Globalization;
using JobTracker.Application.Abstractions.Ia;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using MediatR;

namespace JobTracker.Application.Features.Diplomes.LireDocumentDiplome;

/// <summary>
/// Vérifie le fichier, le fait lire par l'IA, puis cherche si un diplôme déjà enregistré lui correspond : une
/// évaluation comparative ou un relevé de notes se rattache alors à ce diplôme au lieu d'en créer un nouveau.
/// </summary>
/// <exception cref="DomainException">Si le fichier n'est pas un PDF ou une photo.</exception>
/// <exception cref="ServiceIaIndisponibleException">Si le service d'IA ne répond pas.</exception>
public sealed class LireDocumentDiplomeCommandHandler(IServiceIa serviceIa, IDiplomeRepository repository)
    : IRequestHandler<LireDocumentDiplomeCommand, LectureDiplomeDto>
{
    /// <inheritdoc />
    public async Task<LectureDiplomeDto> Handle(LireDocumentDiplomeCommand request, CancellationToken cancellationToken)
    {
        var (nom, type) = FichierJustificatif.Verifier(request.NomFichier, request.Contenu);
        var lu = await serviceIa.LireDocumentDiplomeAsync(nom, request.Contenu, type, cancellationToken);
        var diplomes = await repository.ListerAsync(cancellationToken);

        return new LectureDiplomeDto(
            lu.TypePiece,
            Nettoyer(lu.Titre, Diplome.LongueurMaxTexte),
            Nettoyer(lu.Etablissement, Diplome.LongueurMaxTexte),
            Nettoyer(lu.Pays, Diplome.LongueurMaxPays),
            lu.AnneeObtention is >= Diplome.AnneeMin and <= Diplome.AnneeMax ? lu.AnneeObtention : null,
            lu.Niveau,
            Nettoyer(lu.Domaine, Diplome.LongueurMaxTexte),
            lu.NiveauEquivalence,
            TrouverCorrespondant(lu, diplomes)?.Id);
    }

    /// <summary>
    /// Diplôme déjà enregistré qui correspond au document : même établissement (ou même titre) et même année quand
    /// elle est connue. Une copie du diplôme lui-même ne se rattache à rien, pour qu'on puisse enregistrer deux
    /// diplômes du même établissement.
    /// </summary>
    internal static Diplome? TrouverCorrespondant(DocumentDiplomeLu lu, IReadOnlyList<Diplome> diplomes)
    {
        if (lu.TypePiece is null or TypePieceDiplome.Diplome || diplomes.Count == 0)
        {
            return null;
        }

        var candidats = diplomes
            .Where(d => lu.AnneeObtention is null || d.AnneeObtention is null || d.AnneeObtention == lu.AnneeObtention)
            .Where(d => Proche(d.Etablissement, lu.Etablissement) || Proche(d.Titre, lu.Titre))
            .ToList();

        // En cas de doute (plusieurs diplômes possibles), l'utilisateur choisit lui-même.
        return candidats.Count == 1 ? candidats[0] : null;
    }

    /// <summary>Vrai si l'un des deux textes contient l'autre, sans tenir compte de la casse ni des accents.</summary>
    private static bool Proche(string? a, string? b)
    {
        if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b))
        {
            return false;
        }

        var comparaison = CultureInfo.InvariantCulture.CompareInfo;
        const CompareOptions options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        return comparaison.IndexOf(a.Trim(), b.Trim(), options) >= 0
            || comparaison.IndexOf(b.Trim(), a.Trim(), options) >= 0;
    }

    /// <summary>Retire les espaces superflus et tronque au maximum accepté par la fiche.</summary>
    private static string? Nettoyer(string? texte, int longueurMax)
    {
        if (string.IsNullOrWhiteSpace(texte))
        {
            return null;
        }

        var valeur = texte.Trim();
        return valeur.Length > longueurMax ? valeur[..longueurMax].TrimEnd() : valeur;
    }
}
